using System.Threading.Channels;
using DreamCore.Models;
using DreamCore.Network;
using DreamCore.Network.Models;
using NativeTcp = System.Net.Sockets.TcpClient;

namespace DreamCore.Tests;

/// <summary>
/// Client tối giản đóng vai Unity: dùng đúng Library/Network + MemoryPack như Unity.
/// </summary>
public sealed class TestClient : BaseClient<MessageTag>, IRequester<MessageTag>, IDisposable
{
    public Tcp<MessageTag> Tcp { get; }
    public ConnectResult? Connection { get; private set; }
    public Channel<object> Pushes { get; } = Channel.CreateUnbounded<object>();
    private readonly TaskCompletionSource disconnected = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public Task Disconnected => disconnected.Task;

    private TestClient(NativeTcp native)
    {
        Tcp = new Tcp<MessageTag>(native);
        AddProtocol(Tcp);
        Tcp.StartRead();
    }

    public static async Task<TestClient> OpenAsync(int port)
    {
        var native = new NativeTcp();
        await native.ConnectAsync("127.0.0.1", port);
        return new TestClient(native);
    }

    /// <summary>Connect + CheckVersion (giống UnauthenticatedClient bên Unity).</summary>
    public static async Task<TestClient> ConnectAsync(int port, string version = ServerFixture.Version)
    {
        var client = await OpenAsync(port);
        client.Connection = await client.SendAndWait<ConnectResult>(MessageTag.Connect, MessageTag.ConnectResult);
        var check = await client.SendAndWait<CheckVersionResult>(MessageTag.CheckVersion, MessageTag.CheckVersionResult,
            new CheckVersion { Version = version });
        if (!check.Success) throw new InvalidOperationException(check.Message);
        return client;
    }

    /// <summary>Gửi tag A, chờ tag B (dùng cho Connect/CheckVersion/Reconnect: request và response khác tag).</summary>
    public async Task<T> SendAndWait<T>(MessageTag send, MessageTag response, object? body = null)
    {
        var tcs = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        AddRequest(response, reader => tcs.TrySetResult(reader.MemRead<T>()), 5000, ex => tcs.TrySetException(ex));
        switch (body)
        {
            case null: this.Send(send); break;
            case CheckVersion v: this.MemSend(send, v); break;
            case Reconnect r: this.MemSend(send, r); break;
            default: throw new NotSupportedException(body.GetType().Name);
        }
        return await tcs.Task;
    }

    /// <summary>Request/response cùng tag (giống MemRequestWait bên Unity).</summary>
    public async Task<TResult> Request<TResult, TBody>(MessageTag tag, TBody body)
    {
        var reader = await this.MemRequestWait(tag, body, 5000);
        return reader.MemRead<TResult>();
    }

    public async Task<LoginResult> RegisterAndLogin(string username, string password = "secret123")
    {
        var register = await Request<RegisterResult, RegisterRequest>(MessageTag.RegisterRequest,
            new RegisterRequest { Username = username, Password = password });
        Assert.True(register.Success, register.Message);
        return await Login(username, password);
    }

    public Task<LoginResult> Login(string username, string password = "secret123")
    {
        ILogin login = new LoginWithUsernamePassword { Username = username, Password = password };
        return Request<LoginResult, ILogin>(MessageTag.LoginRequest, login);
    }

    public async Task<T> NextPush<T>(int timeoutMs = 5000)
    {
        using var cts = new CancellationTokenSource(timeoutMs);
        while (true)
        {
            var item = await Pushes.Reader.ReadAsync(cts.Token);
            if (item is T t) return t;
        }
    }

    protected override void HandleMessage(Message<MessageTag> message)
    {
        switch (message.Tag)
        {
            case MessageTag.Ping:
                this.Send(MessageTag.Pong);
                break;
            case MessageTag.ChatMessage:
                Pushes.Writer.TryWrite(message.Reader.MemRead<ChatMessage>());
                break;
            case MessageTag.Kick:
                Pushes.Writer.TryWrite(message.Reader.MemRead<KickNotify>());
                break;
        }
    }

    protected override void OnDisconnected(IProtocol<MessageTag> protocol)
    {
        disconnected.TrySetResult();
    }

    public void Send(Span<byte> data) => Tcp.Send(data);

    public void AddRequest(MessageTag tag, Action<IReader> response, int timeoutMilliseconds = 0, Action<Exception>? onError = null)
        => AddRequest(Tcp, tag, response, timeoutMilliseconds, onError);

    public void Dispose() => Tcp.Disconnect();
}
