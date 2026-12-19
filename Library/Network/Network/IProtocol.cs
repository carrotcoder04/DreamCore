using System;
using System.Net;

namespace Network
{
    public interface IProtocol<T> : IRequester<T>
        where T : unmanaged,Enum
    {
        IClient<T> Client { get; }
        IPEndPoint EndPoint { get; }
        bool IsConnected { get; }
        long Traffic { get; }
        long SendTraffic { get; }
        long ReceiveTraffic { get; }
        void StartRead();
        void Disconnect();
        void OnAddTo(IClient<T> client);
        void OnRemove(IClient<T> client);
    }
}
