using DreamCore.Localization;
using DreamCore.Network.Models;

namespace DreamCore.Network.Core;

/// <summary>
/// Ví dụ core handler: chat thế giới. Được thêm ở Client.OnEnterGame, gỡ ở Client.OnLeaveGame.
/// Client gửi ChatSend -> server trả Result cho người gửi, rồi phát ChatMessage cho mọi người đang trong game.
/// </summary>
public class ChatHandler(Client client) : IClientHandler
{
    public void OnEnter()
    {
    }

    public void Handle(Message<MessageTag> message)
    {
        var tag = message.Tag;
        var reader = message.Reader;
        if (tag == MessageTag.ChatSend)
        {
            var request = reader.MemRead<ChatSend>();
            var text = request.Text?.Trim() ?? string.Empty;
            if (text.Length == 0 || text.Length > 200)
            {
                client.MemSend(MessageTag.ChatSend, new Result()
                {
                    Success = false,
                    Message = text.Length == 0 ? Strings.ChatEmpty : Strings.ChatTooLong,
                });
                return;
            }

            var user = client.UserData!;
            client.MemSend(MessageTag.ChatSend, new Result()
            {
                Success = true,
            });
            var chat = new ChatMessage()
            {
                UserId = user.Id,
                DisplayName = user.DisplayName,
                Text = text,
                Time = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            };
            foreach (var other in TcpServer.Instance.GetClientsOnline())
            {
                if (other.GetHandler<ChatHandler>() != null)
                {
                    other.MemSend(MessageTag.ChatMessage, chat);
                }
            }
        }
    }

    public void OnLeave()
    {
    }

    public void OnDisconnect(IProtocol<MessageTag> protocol)
    {
    }

    private static readonly MessageTag[] handlers = { MessageTag.ChatSend };
    public MessageTag[] HandleTag => handlers;
}
