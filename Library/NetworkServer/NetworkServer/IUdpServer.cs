using System;
using System.Net;

namespace NetworkServer
{
    public interface IUdpServer<T> : IServer
        where T : unmanaged, Enum
    {
        void Add(Udp<T> udpServerPeer);
        void Send(byte[] data, IPEndPoint endPoint);
        void Remove(Udp<T> udpServerPeer);
    }
}