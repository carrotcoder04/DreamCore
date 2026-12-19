using System;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
namespace NetworkServer
{
    public class BaseUdpServer<T> : IUdpServer<T>
    where T : unmanaged, Enum
    {
        private ConcurrentDictionary<IPEndPoint, Udp<T>> clients = new ConcurrentDictionary<IPEndPoint, Udp<T>>();
        protected ConcurrentDictionary<IPEndPoint, Udp<T>> Clients => clients;
        public bool IsRunning { get; private set; }

        public int Port => ((IPEndPoint)udp.Client.LocalEndPoint).Port;

        private UdpClient udp;
        public BaseUdpServer(int port)
        {
            udp = new UdpClient(port);
            Initialize();
        }

        public BaseUdpServer(UdpClient udp)
        {
            this.udp = udp;
            Initialize();
        }
        private void Initialize()
        {
            udp.Client.ReceiveBufferSize = 1024 * 1024 * 10;
            udp.Client.SendBufferSize = 1024 * 1024 * 10;
        }
        void IUdpServer<T>.Add(Udp<T> udpServerPeer)
        {
            var endPoint = udpServerPeer.EndPoint;
            clients.TryAdd(endPoint, udpServerPeer);
        }

        void IUdpServer<T>.Remove(Udp<T> udpServerPeer)
        {
            var endPoint = udpServerPeer.EndPoint;
            clients.TryRemove(endPoint, out _);
        }

        public void Send(byte[] data, IPEndPoint endPoint)
        {
            udp.SendAsync(data, data.Length, endPoint);
        }
        protected virtual void OnRun()
        {

        }
        protected virtual void OnStop()
        {

        }
        public void Run()
        {
            if (IsRunning)
            {
                return;
            }
            IsRunning = true;
            OnRun();
            _ = ReadLoop();
        }
        protected virtual void OnError(Exception ex) { }
        protected virtual Udp<T> OnAccept(IPEndPoint endPoint, byte[] data)
        {
            var peer = new Udp<T>(endPoint, this);
            return peer;
        }
        private async Task ReadLoop()
        {
            while (IsRunning)
            {
                try
                {
                    var result = await udp.ReceiveAsync();
                    var endPoint = result.RemoteEndPoint;
                    if (clients.TryGetValue(endPoint, out var peer))
                    {
                        _ = Task.Run(() =>
                        {
                            peer.OnMessage(result.Buffer);
                        });
                    }
                    else
                    {
                        var newPeer = OnAccept(endPoint, result.Buffer);
                        if (newPeer != null)
                        {
                            //Add(newPeer);
                            newPeer.StartRead();
                        }
                    }
                }
                catch (Exception ex)
                {
                    OnError(ex);
                }
            }
        }
        public void Stop()
        {
            if (!IsRunning)
            {
                return;
            }
            IsRunning = false;
            udp.Dispose();
            OnStop();
        }
    }
}
