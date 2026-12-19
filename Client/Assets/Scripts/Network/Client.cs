using System;
using Network.ClientState;
using Network.Core;
using Network.Models;
using UnityEngine;

namespace Network
{
    /// <summary>
    /// Kết nối đã qua Connect + CheckVersion. Giống server, có 2 module:
    ///   stateModule : đúng 1 state (AuthState -> LobbyState -> ...)
    ///   CoreModule  : các handler chạy song song mọi state (SessionHandler, ChatHandler...)
    /// Gói tin được xử lý trên network thread: muốn đụng tới Unity (UI, GameObject) phải qua NetworkManager.Instance.Invoke.
    /// </summary>
    public class Client : ClientConnection, IRequester<MessageTag>
    {
        public static Client Instance { get; private set; }
        private MessageStateHandler<MessageTag, MessageState> stateModule;
        public CoreMessageHandler<MessageTag> CoreModule { get; private set; }
        public UserInfo User { get; private set; }
        public IClientState State => stateModule.State as IClientState;
        public bool IsLogout { get; private set; }
        public event Action OnDisconnect;

        public Client(UnauthenticatedClient client)
        {
            var tcpClient = client.TcpClient;
            Instance = this;
            CoreModule = new CoreMessageHandler<MessageTag>();
            stateModule = new MessageStateHandler<MessageTag, MessageState>();
            CoreModule.RemoveHandler<SessionHandler>();
            CoreModule.AddHandler(new SessionHandler());
            AddModule(CoreModule);
            AddModule(stateModule);
            // Chuyển socket sau cùng, khi module đã sẵn sàng.
            client.TransferProtocol(tcpClient, this);
            TcpClient = tcpClient;
        }

        public void SetLogout(bool isLogout)
        {
            IsLogout = isLogout;
        }

        public void SetUser(UserInfo user)
        {
            User = user;
        }

        public void ChangeState(IClientState state)
        {
            stateModule.ChangeState(state);
        }

        public TH GetHandler<TH>() where TH : IClientHandler
        {
            return CoreModule.GetHandler<TH>();
        }

        /// <summary>
        /// Gọi khi vào game (PlayRequest thành công). Thêm core handler cho gameplay ở đây, giống server.
        /// </summary>
        public void OnEnterGame()
        {
            SetLogout(false);
            var module = CoreModule;
            module.RemoveHandler<ChatHandler>();
            module.AddHandler(new ChatHandler());
            // module.RemoveHandler<InventoryHandler>();
            // module.AddHandler(new InventoryHandler());
        }

        public void OnLeaveGame()
        {
            CoreModule.RemoveHandler<ChatHandler>();
        }

        protected override void OnError(IProtocol<MessageTag> protocol, Exception ex)
        {
            Debug.LogException(ex);
        }

        protected override void OnDisconnected(IProtocol<MessageTag> protocol)
        {
            base.OnDisconnected(protocol);
            NetworkManager.Instance.Invoke(() => { OnDisconnect?.Invoke(); });
        }

        public void Send(Span<byte> data)
        {
            TcpClient.Send(data);
        }

        public void AddRequest(MessageTag tag, Action<IReader> response, int timeoutMilliseconds = 0,
            Action<Exception> onError = null)
        {
            AddRequest(TcpClient, tag, response, timeoutMilliseconds, onError);
        }
    }
}
