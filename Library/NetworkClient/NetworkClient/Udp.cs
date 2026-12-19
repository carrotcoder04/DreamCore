using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Network;
using Network.Extensions;

namespace NetworkClient
{
    public class Udp<T> : IProtocol<T>
        where T : unmanaged, Enum
    {
        public IClient<T> Client { get; private set; }

        public IPEndPoint EndPoint { get; private set; }

        public bool IsConnected { get; private set; }

        private long sendTraffic;
        private long receiveTraffic;

        public long SendTraffic => Interlocked.Read(ref sendTraffic);
        public long ReceiveTraffic => Interlocked.Read(ref receiveTraffic);
        public long Traffic => SendTraffic + ReceiveTraffic;

        private readonly UdpClient udp;
        public Udp(IPEndPoint endPoint, UdpClient udp)
        {
            IsConnected = true;
            EndPoint = endPoint;
            this.udp = udp;
            udp.Connect(endPoint);
        }

        public void AddRequest(T tag, Action<IReader> response, int timeoutMilliseconds = 0,
            Action<Exception> onError = null)
        {
            Client?.AddRequest(this, tag, response, timeoutMilliseconds, onError);
        }

        public void Disconnect()
        {
            if (!IsConnected) return;
            IsConnected = false;
            udp.Dispose();
            Client?.OnDisconnected(this);
        }

        public void OnAddTo(IClient<T> client)
        {
            Client = client;
        }

        public void OnRemove(IClient<T> client)
        {
            Client = null;
        }
        public void Send(Span<byte> data)
        {
            try
            {
                udp.Send(data.ToArray(), data.Length);
                Interlocked.Add(ref sendTraffic, data.Length);
            }
            catch (SocketException)
            {
                Disconnect();
                return;
            }
            catch (IOException)
            {
                Disconnect();
                return;
            }
            catch (ObjectDisposedException)
            {
                return;
            }
            catch (Exception ex)
            {
                Client?.OnError(this, ex);
            }
        }
        public void OnMessage(byte[] data)
        {
            Interlocked.Add(ref receiveTraffic, data.Length);
            var reader = new Reader(data);
            var header = reader.Read<Header<T>>();
            var message = new Message<T>(header.Tag, reader, this);
            Client?.OnMessage(message);
        }
        private async Task ReadLoop()
        {
            while (IsConnected)
            {
                try
                {
                    var result = await udp.ReceiveAsync();
                    OnMessage(result.Buffer);
                }
                catch (Exception ex)
                {
                    if (!IsConnected)
                    {
                        return;
                    }

                    Client?.OnError(this, ex);
                }
            }
        }
        public void StartRead()
        {
            Send(new byte[1]);
            _ = ReadLoop();
        }
    }
}
