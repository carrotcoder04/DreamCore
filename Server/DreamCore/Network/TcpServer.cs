using System.Collections.Concurrent;
using System.Net.Sockets;
using DreamCore.Localization;
using DreamCore.Models;
using DreamCore.Network.ClientState;
using NetworkServer;
using Serilog;

namespace DreamCore.Network;

/// <summary>
/// Server TCP (Library/NetworkServer). Giữ 3 danh sách giống MTS:
///   unauthenticatedClients: vừa accept, chưa Connect/CheckVersion
///   clients               : đang online
///   disconnectedClients   : vừa rớt mạng, giữ ReconnectWindow (mặc định 5 phút) để client Reconnect{Id, Key}
/// </summary>
public class TcpServer : BaseTcpServer
{
    public static TcpServer Instance { get; private set; } = null!;
    public static TimeSpan ReconnectWindow { get; set; } = TimeSpan.FromMinutes(5);
    private readonly ConcurrentDictionary<int, UnauthenticatedClient> unauthenticatedClients = new();
    private readonly ConcurrentDictionary<int, Client> clients = new();
    private readonly ConcurrentDictionary<int, Client> disconnectedClients = new();
    private readonly HashSet<string> acceptVersions;
    private int currentId = int.MinValue;

    public TcpServer(int port, IEnumerable<string> acceptVersions) : base(port)
    {
        this.acceptVersions = new HashSet<string>(acceptVersions);
        Instance = this;
    }

    protected override void OnAccept(System.Net.Sockets.TcpClient tcpClient)
    {
        var id = Interlocked.Increment(ref currentId);
        var key = Utils.Utils.GenerateSecureString(20);
        var unauth = new UnauthenticatedClient(id, key, tcpClient);
        unauthenticatedClients.TryAdd(id, unauth);
    }

    protected override void OnError(Exception ex)
    {
        if (ex is SocketException socketException)
        {
            Log.Debug(socketException, "TCP socket error ignored");
            return;
        }
        Log.Error(ex, "TCP server error");
    }

    protected override void OnRun()
    {
        Log.Information("TCP server is running on port {Port}", Port);
    }

    protected override void OnStop()
    {
        Log.Information("TCP server stopped");
    }

    /// <summary>Danh sách version client được phép (appsettings: Network:AcceptVersions). Rỗng = cho tất cả.</summary>
    public bool IsVersionAccepted(string version)
    {
        return acceptVersions.Count == 0 || acceptVersions.Contains(version);
    }

    public void Remove(UnauthenticatedClient unauthenticatedClient)
    {
        unauthenticatedClients.TryRemove(unauthenticatedClient.Id, out _);
    }

    public async Task Remove(Client client)
    {
        clients.TryRemove(client.Id, out _);
        disconnectedClients.TryAdd(client.Id, client);
        await Task.Delay(ReconnectWindow);
        if (disconnectedClients.TryRemove(client.Id, out _))
        {
            client.InvokeDisconnectedSessionExpired();
        }
    }

    public void AuthenticatedSuccess(UnauthenticatedClient client)
    {
        // Protocol được chuyển sang Client mới nên OnDisconnected của UnauthenticatedClient sẽ không bao giờ chạy;
        // phải xoá ở đây, nếu không nó giữ tham chiếu tới Tcp -> Client mãi mãi.
        unauthenticatedClients.TryRemove(client.Id, out _);
        var newClient = new Client(client);
        clients.TryAdd(client.Id, newClient);
        newClient.ChangeState(new AuthState(newClient));
    }

    public async Task SaveClients()
    {
        var semaphore = new SemaphoreSlim(10);
        var all = clients.Values.Concat(disconnectedClients.Values).ToArray();
        var tasks = all.Select(async client =>
        {
            await semaphore.WaitAsync();
            try
            {
                await client.SaveChanges();
            }
            finally
            {
                semaphore.Release();
            }
        });
        await Task.WhenAll(tasks);
        Log.Information("Saved {ClientCount} clients", all.Length);
    }

    public Client? GetClientOnline(int userId)
    {
        return clients.Values.FirstOrDefault(x => x.IsLoggedIn() && x.UserData!.Id == userId);
    }

    public bool IsClientOnline(Client client)
    {
        return clients.ContainsKey(client.Id);
    }

    public Client? GetDisconnectedClient(Reconnect request)
    {
        if (disconnectedClients.TryGetValue(request.Id, out var client) && client.Key == request.Key)
        {
            return client;
        }
        return null;
    }

    public Client? GetDisconnectedClientHasLogin(int userId)
    {
        return disconnectedClients.Values.FirstOrDefault(x => x.IsLoggedIn() && x.UserData!.Id == userId);
    }

    public void RemoveDisconnectClient(Client client)
    {
        if (disconnectedClients.TryRemove(client.Id, out _))
        {
            client.InvokeDisconnectedSessionExpired();
        }
    }

    public void OnReconnected(Client client)
    {
        clients.TryAdd(client.Id, client);
        if (disconnectedClients.TryRemove(client.Id, out _))
        {
            client.InvokeSessionReconnected();
        }
    }

    public Client[] GetClientsOnline()
    {
        return clients.Values.ToArray();
    }

    public Client[] GetClientsDisconnected()
    {
        return disconnectedClients.Values.ToArray();
    }
}
