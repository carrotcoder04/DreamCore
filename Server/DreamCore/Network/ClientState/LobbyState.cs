using DreamCore.Network.Models;

namespace DreamCore.Network.ClientState;

/// <summary>
/// State khi đã vào game. Dự án thật thay bằng state riêng (SelectCharacter, AllMaps, Combat...).
/// Gói tin dùng chung mọi state (chat, inventory...) đặt ở Network/Core dưới dạng IClientHandler.
/// </summary>
public class LobbyState(Client client) : IClientState
{
    public MessageState State => MessageState.LobbyState;

    public void OnEnter()
    {
    }

    public void Handle(Message<MessageTag> message)
    {
        var tag = message.Tag;
        if (tag == MessageTag.GetOnlinePlayers)
        {
            var players = TcpServer.Instance.GetClientsOnline()
                .Where(x => x.IsInGame() && x.UserData != null)
                .Select(x => new UserInfo(x.UserData!))
                .ToArray();
            client.MemSend(MessageTag.GetOnlinePlayers, new OnlinePlayers()
            {
                Players = players,
            });
        }
        else if (tag == MessageTag.LeaveLobby)
        {
            lock (client.StateLock)
            {
                client.OnLeaveGame();
                client.ChangeState(new AuthState(client));
            }
            client.MemSend(MessageTag.LeaveLobby, new Result()
            {
                Success = true,
            });
        }
    }

    public void OnLeave()
    {
    }

    public void OnDisconnect(IProtocol<MessageTag> protocol)
    {
    }
}
