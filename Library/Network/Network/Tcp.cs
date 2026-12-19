using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Network.Extensions;

namespace Network
{
    public class Tcp<T> : IProtocol<T>
        where T : unmanaged, Enum
    {
        private TcpClient client;
        private NetworkStream stream;
        public bool IsConnected => client != null && client.Connected;
        public IPEndPoint EndPoint { get; private set; }

        private long sendTraffic;
        private long receiveTraffic;

        public long SendTraffic => Interlocked.Read(ref sendTraffic);
        public long ReceiveTraffic => Interlocked.Read(ref receiveTraffic);
        public long Traffic => SendTraffic + ReceiveTraffic;

        public IClient<T> Client { get; private set; }
        private bool isExecutedDisconnect;
        private bool isReading;
        private CancellationTokenSource cts;
        private readonly object readLock = new object();
        private readonly object sendLock = new object();
        private Task readTask;
        private Task sendTask = Task.CompletedTask;

        public Tcp(TcpClient client)
        {
            SetClient(client);
        }

        private bool SetClient(TcpClient client)
        {
            try
            {
                cts = new CancellationTokenSource();
                this.client = client;
                if (client != null && client.Client != null && client.Connected)
                {
                    EndPoint = client.Client.RemoteEndPoint as IPEndPoint;
                    stream = client.GetStream();
                    return true;
                }
            }
            catch
            {
                //
            }

            return false;
        }

        public void StartRead()
        {
            lock (readLock)
            {
                if (stream == null)
                {
                    Disconnect();
                    return;
                }

                if (isReading && readTask != null && !readTask.IsCompleted)
                {
                    return;
                }

                isExecutedDisconnect = false;
                isReading = true;
                Client.OnConnected(this);
                readTask = Task.Run(ReadLoop, cts.Token);
            }
        }

        public void StopRead()
        {
            isReading = false;
            cts?.Cancel();
        }

        protected virtual void OnReconnected()
        {
        }

        public void Reconnect(Tcp<T> newSession)
        {
            newSession.StopRead();
            stream?.Dispose();
            client?.Dispose();

            if (SetClient(newSession.client))
            {
                isExecutedDisconnect = false;
                isReading = true;
                lock (readLock)
                {
                    readTask = Task.Run(ReadLoop, cts.Token);
                }
                OnReconnected();
            }
            else
            {
                Disconnect();
            }
        }

        private async Task ReadLoop()
        {
            var headerBuffer = new byte[Utils.SizeOf<Header<T>>()];
            while (IsConnected && isReading)
            {
                try
                {
                    await ReadFullAsync(headerBuffer, headerBuffer.Length);
                    var reader = new Reader(headerBuffer);
                    var header = reader.Read<Header<T>>();
                    if (!Client.ValidatePacketSize(header.Length))
                    {
                        throw new InvalidPacketSizeException();
                    }

                    var data = new byte[header.Length];
                    await ReadFullAsync(data, data.Length);
                    Interlocked.Add(ref receiveTraffic, headerBuffer.Length + data.Length);
                    reader = new Reader(data);
                    var message = new Message<T>(header.Tag, reader, this);
                    Client.OnMessage(message);
                }
                catch (OperationCanceledException)
                {
                    return;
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
                    Disconnect();
                    return;
                }
                catch (Exception ex)
                {
                    Client?.OnError(this, ex);
                }
            }
        }

        private async Task ReadFullAsync(byte[] buffer, int size)
        {
            int offset = 0;
            while (offset < size)
            {
                int r = await stream.ReadAsync(buffer, offset, size - offset, cts.Token);
                if (r == 0) throw new IOException("Disconnected");
                offset += r;
            }
        }

        public Task SendAsync(byte[] data)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            lock (sendLock)
            {
                sendTask = SendQueuedAsync(sendTask, data);
                return sendTask;
            }
        }

        private async Task SendQueuedAsync(Task previousSend, byte[] data)
        {
            try
            {
                try
                {
                    await previousSend.ConfigureAwait(false);
                }
                catch
                {
                    // Each queued send reports its own error below.
                }

                if (stream == null)
                {
                    Disconnect();
                    return;
                }
                await stream.WriteAsync(data, 0, data.Length, cts.Token).ConfigureAwait(false);
                Interlocked.Add(ref sendTraffic, data.Length);
            }
            catch (OperationCanceledException)
            {
            }
            catch (SocketException)
            {
                Disconnect();
            }
            catch (IOException)
            {
                Disconnect();
            }
            catch (ObjectDisposedException)
            {
                Disconnect();
            }
            catch (Exception ex)
            {
                Client?.OnError(this, ex);
            }
        }

        public void Send(Span<byte> data)
        {
            _ = SendAsync(data.ToArray());
        }

        public void Disconnect()
        {
            if (isExecutedDisconnect)
            {
                return;
            }

            isExecutedDisconnect = true;
            stream?.Dispose();
            client?.Dispose();
            Client?.OnDisconnected(this);
        }

        void IRequester<T>.AddRequest(T tag, Action<IReader> response, int timeoutMilliseconds,
            Action<Exception> onError)
        {
            Client.AddRequest(this, tag, response, timeoutMilliseconds, onError);
        }

        void IProtocol<T>.OnAddTo(IClient<T> client)
        {
            Client = client;
        }

        void IProtocol<T>.OnRemove(IClient<T> client)
        {
            Client = null;
        }
    }
}
