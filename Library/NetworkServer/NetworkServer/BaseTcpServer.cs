using System;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;

namespace NetworkServer
{
    public class BaseTcpServer : IServer
    {
        private TcpListener listener;
        public bool IsRunning { get; private set; }

        public int Port => ((IPEndPoint)listener.LocalEndpoint).Port;
        public BaseTcpServer(int port)
        {
            listener = new TcpListener(IPAddress.Any, port);
        }
        protected virtual void OnRun()
        {

        }
        protected virtual void OnAccept(TcpClient tcpClient)
        {

        }
        protected virtual void OnStop()
        {

        }
        protected async Task ReadLoop()
        {
            while (IsRunning)
            {
                try
                {
                    var tcpClient = await listener.AcceptTcpClientAsync();
                    OnAccept(tcpClient);
                }
                catch (Exception ex)
                {
                    if (!IsRunning)
                    {
                        return;
                    }

                    OnError(ex);
                }
            }
        }
        protected virtual void OnError(Exception ex)
        {

        }
        public void Run()
        {
            if (IsRunning)
            {
                return;
            }
            IsRunning = true;
            listener.Start();
            OnRun();
            Task.Run(ReadLoop);
        }

        public void Stop()
        {
            if (!IsRunning)
            {
                return;
            }
            IsRunning = false;
            listener.Stop();
            OnStop();
        }
    }
}
