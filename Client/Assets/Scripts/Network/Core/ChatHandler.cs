using System.Threading.Tasks;
using Network.Callback;
using Network.Extensions.MemoryPack;
using Network.Models;

namespace Network.Core
{
    /// <summary>
    /// Ví dụ core handler: chat thế giới. Thêm ở Client.OnEnterGame.
    /// </summary>
    public class ChatHandler : IClientHandler
    {
        private IChatCallback callback;

        public void SetCallback(IChatCallback callback)
        {
            this.callback = callback;
        }

        public void OnEnter()
        {
        }

        public void Handle(Message<MessageTag> message)
        {
            if (message.Tag == MessageTag.ChatMessage)
            {
                var chat = message.Reader.MemRead<ChatMessage>();
                NetworkManager.Instance.Invoke(() => { callback?.OnChatMessage(chat); });
            }
        }

        public async Task<Result> Send(string text)
        {
            return await Client.Instance.MemRequestAsync<Result, ChatSend>(MessageTag.ChatSend, new ChatSend() { Text = text });
        }

        public void OnLeave()
        {
        }

        public void OnDisconnect(IProtocol<MessageTag> protocol)
        {
        }

        private static readonly MessageTag[] handlers = { MessageTag.ChatMessage };
        public MessageTag[] HandleTag => handlers;
    }
}
