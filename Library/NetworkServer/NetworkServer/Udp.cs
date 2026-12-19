using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using Network;
using Network.Extensions;

namespace NetworkServer
{
    public class Udp<T> : IProtocol<T>
        where T : unmanaged, Enum
    {
        public IClient<T> Client { get; private set; }

        public IPEndPoint EndPoint { get; private set; }
        private IUdpServer<T> server;
        public long Traffic { get; private set; }
        public long SendTraffic { get; }
        public long ReceiveTraffic { get; }

        public bool IsConnected { get; private set; }

        public Udp(IPEndPoint endPoint, IUdpServer<T> server)
        {
            IsConnected = true;
            this.EndPoint = endPoint;
            this.server = server;
        }

        public void AddRequest(T tag, Action<IReader> response, int timeoutMilliseconds = 0,
            Action<Exception> onError = null)
        {
            Client.AddRequest(this, tag, response, timeoutMilliseconds, onError);
        }

        public void Disconnect()
        {
            if (!IsConnected) return;
            IsConnected = false;
            server.Remove(this);
            Client.OnDisconnected(this);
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
                server.Send(data.ToArray(), EndPoint);
                Traffic += data.Length;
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
                Client.OnError(this, ex);
            }
        }

        public void OnMessage(byte[] data)
        {
            try
            {
                Traffic += data.Length;
                var reader = new Reader(data);
                var header = reader.Read<Header<T>>();
                var message = new Message<T>(header.Tag, reader, this);
                Client.OnMessage(message);
            }
            catch (Exception ex)
            {
                Client.OnError(this, ex);
            }
        }

        public void StartRead()
        {
            Client.OnConnected(this);
        }

        public void AddRequest(T tag, Action<IReader> response, int timeoutMilliseconds)
        {
            Client.AddRequest(this, tag, response, timeoutMilliseconds);
        }
    }
}