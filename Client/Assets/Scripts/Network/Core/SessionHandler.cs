using System;
using Network.Extensions;
using Network.Extensions.MemoryPack;
using Network.Models;

namespace Network.Core
{
    /// <summary>
    /// Trả Pong khi server Ping (server ngắt nếu 45 giây không thấy Pong). Nhận Kick khi tài khoản đăng nhập nơi khác.
    /// </summary>
    public class SessionHandler : IClientHandler
    {
        /// <summary>Gọi trên main thread. Server đã đưa client về AuthState (client cũng tự về AuthState): UI quay lại màn đăng nhập.</summary>
        public static event Action<KickNotify> Kicked;

        public DateTime LastPing { get; private set; } = DateTime.UtcNow;

        public void OnEnter()
        {
        }

        public void Handle(Message<MessageTag> message)
        {
            var tag = message.Tag;
            var client = Client.Instance;
            if (tag == MessageTag.Ping)
            {
                LastPing = DateTime.UtcNow;
                client.Send(MessageTag.Pong);
            }
            else if (tag == MessageTag.Kick)
            {
                var notify = message.Reader.MemRead<KickNotify>();
                client.SetUser(null);
                client.OnLeaveGame();
                client.ChangeState(new ClientState.AuthState(null));
                NetworkManager.Instance.Invoke(() => { Kicked?.Invoke(notify); });
            }
        }

        public void OnLeave()
        {
        }

        public void OnDisconnect(IProtocol<MessageTag> protocol)
        {
        }

        private static readonly MessageTag[] handlers = { MessageTag.Ping, MessageTag.Pong, MessageTag.Kick };
        public MessageTag[] HandleTag => handlers;
    }
}
