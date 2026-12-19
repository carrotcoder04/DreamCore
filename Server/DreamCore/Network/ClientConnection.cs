using NativeTcp = System.Net.Sockets.TcpClient;

namespace DreamCore.Network;

/// <summary>
/// Gốc chung của UnauthenticatedClient (chưa xác thực) và Client (đã qua Connect + CheckVersion).
/// </summary>
public abstract class ClientConnection : BaseClient<MessageTag>
{
    public TcpClient TcpClient { get; protected set; } = null!;

    public ClientConnection()
    {
    }

    public ClientConnection(NativeTcp client)
    {
        TcpClient = new TcpClient(client);
        AddProtocol(TcpClient);
        TcpClient.StartRead();
    }

    public void AddReconnectedListener(Action onReconnected)
    {
        TcpClient.ReconnectedSuccess += onReconnected;
    }

    public void RemoveReconnectedListener(Action onReconnected)
    {
        TcpClient.ReconnectedSuccess -= onReconnected;
    }
}
