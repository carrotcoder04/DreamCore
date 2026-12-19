using Network.Callback;
using Network.Extensions;
using Network.Extensions.MemoryPack;
using Network.Models;
using NativeTcp = System.Net.Sockets.TcpClient;

namespace Network
{
    /// <summary>
    /// Kết nối mới mở, chưa xác thực. Giống server:
    ///   ConnectState     : gửi Connect -> nhận ConnectResult{Id, Key} -> sang CheckVersionState
    ///                      (khi kết nối lại thì KHÔNG gửi Connect, ReconnectManager gửi Reconnect{Id, Key})
    ///   CheckVersionState: gửi CheckVersion{Version} -> hợp lệ thì NetworkManager.AuthenticatedSuccess() tạo Client
    /// </summary>
    public class UnauthenticatedClient : ClientConnection
    {
        private enum MessageState
        {
            ConnectState,
            CheckVersionState
        }

        private class CheckVersionState : IMessageState<MessageTag, MessageState>
        {
            private UnauthenticatedClient client;

            public CheckVersionState(UnauthenticatedClient client)
            {
                this.client = client;
            }

            public void OnEnter()
            {
                var request = new CheckVersion() { Version = NetworkManager.Instance.Version };
                client.TcpClient.MemSend(MessageTag.CheckVersion, request);
            }

            public void Handle(Message<MessageTag> message)
            {
                var tag = message.Tag;
                var reader = message.Reader;
                if (tag == MessageTag.CheckVersionResult)
                {
                    var result = reader.MemRead<CheckVersionResult>();
                    var net = NetworkManager.Instance;
                    if (result.Success)
                    {
                        // Chuyển socket sang Client ngay trên network thread để không lỡ gói tin nào.
                        net.AuthenticatedSuccess();
                    }
                    net.Invoke(() => { client.callback.OnCheckVersionResult(result); });
                }
            }

            public void OnLeave()
            {
            }

            public MessageState State => MessageState.CheckVersionState;
        }

        private class ConnectState : IMessageState<MessageTag, MessageState>
        {
            private UnauthenticatedClient client;

            public ConnectState(UnauthenticatedClient client)
            {
                this.client = client;
            }

            public MessageState State => MessageState.ConnectState;

            public void OnEnter()
            {
                if (!client.isReconnect)
                {
                    client.TcpClient.Send(MessageTag.Connect);
                }
            }

            public void Handle(Message<MessageTag> message)
            {
                var tag = message.Tag;
                var reader = message.Reader;
                if (tag == MessageTag.ConnectResult)
                {
                    var result = reader.MemRead<ConnectResult>();
                    var net = NetworkManager.Instance;
                    if (result.Success)
                    {
                        net.SetIdentity(result.Id, result.Key);
                        client.ChangeState(new CheckVersionState(client));
                    }

                    net.Invoke(() => { client.callback.OnConnectResult(result); });
                }
                else if (tag == MessageTag.ReconnectResult)
                {
                    var result = reader.MemRead<Result>();
                    var net = NetworkManager.Instance;
                    if (result.Success)
                    {
                        net.ReconnectSuccess();
                    }

                    net.Invoke(() => { client.callback.OnReconnectResult(result); });
                }
            }

            public void OnLeave()
            {
            }
        }

        private MessageStateHandler<MessageTag, MessageState> module;
        private IUnauthenticatedClientCallback callback;
        private bool isReconnect;

        public UnauthenticatedClient(NativeTcp client, IUnauthenticatedClientCallback callback, bool isReconnect)
        {
            this.isReconnect = isReconnect;
            this.callback = callback;
            module = new MessageStateHandler<MessageTag, MessageState>();
            AddModule(module);
            // Tạo socket sau khi đã có module để gói tin đầu tiên không bị rơi.
            TcpClient = new TcpClient(client);
            AddProtocol(TcpClient);
            TcpClient.StartRead();
            module.ChangeState(new ConnectState(this));
        }

        private void ChangeState(IMessageState<MessageTag, MessageState> state)
        {
            module.ChangeState(state);
        }

        protected override void OnDisconnected(IProtocol<MessageTag> protocol)
        {
            NetworkManager.Instance.Invoke(() => { callback.OnDisconnect(); });
        }
    }
}
