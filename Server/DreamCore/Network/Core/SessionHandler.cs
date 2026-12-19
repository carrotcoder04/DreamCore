using Serilog;

namespace DreamCore.Network.Core;

/// <summary>
/// Ping/Pong giữ kết nối. Server gửi Ping 15 giây/lần, client trả Pong.
/// Quá 45 giây không thấy Pong -> coi như mất mạng, ngắt socket (Client vào hàng chờ reconnect 5 phút).
/// </summary>
public class SessionHandler : IClientHandler
{
    private static readonly TimeSpan PingInterval = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(45);
    private readonly Client client;
    private DateTime lastPong = DateTime.UtcNow;
    private bool isConnected = true;

    public SessionHandler(Client client)
    {
        this.client = client;
        client.OnReconnectedSuccess += OnReconnected;
    }

    private void OnReconnected()
    {
        lastPong = DateTime.UtcNow;
        if (!isConnected)
        {
            isConnected = true;
            _ = SendPingLoop();
        }
    }

    private async Task SendPingLoop()
    {
        while (isConnected)
        {
            await Task.Delay(PingInterval);
            if (!isConnected)
            {
                return;
            }
            if (DateTime.UtcNow - lastPong > Timeout)
            {
                Log.Information("Ping timeout; ClientId={ClientId}", client.Id);
                client.TcpClient.Disconnect();
                return;
            }
            client.Send(MessageTag.Ping);
        }
    }

    public void OnEnter()
    {
        _ = SendPingLoop();
    }

    public void Handle(Message<MessageTag> message)
    {
        var tag = message.Tag;
        if (tag == MessageTag.Ping)
        {
            client.Send(MessageTag.Pong);
        }
        else if (tag == MessageTag.Pong)
        {
            lastPong = DateTime.UtcNow;
        }
    }

    public void OnLeave()
    {
        isConnected = false;
        client.OnReconnectedSuccess -= OnReconnected;
    }

    public void OnDisconnect(IProtocol<MessageTag> protocol)
    {
        isConnected = false;
    }

    private static readonly MessageTag[] handlers = { MessageTag.Ping, MessageTag.Pong };
    public MessageTag[] HandleTag => handlers;
}
