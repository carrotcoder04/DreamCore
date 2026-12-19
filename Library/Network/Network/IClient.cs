using System;

namespace Network
{
    public interface IClient<T>
        where T: unmanaged,Enum
    {
        void OnConnected(IProtocol<T> protocol);
        void OnMessage(Message<T> message);
        void OnDisconnected(IProtocol<T> protocol);
        void OnError(IProtocol<T> protocol,Exception ex);
        void AddProtocol(IProtocol<T> protocol);
        void RemoveProtocol(IProtocol<T> protocol);
        void RemoveProtocol<P>() where P : IProtocol<T>;
        P GetProtocol<P>() where P: IProtocol<T>;
        void AddModule(IMessageModule<T> module);
        void RemoveModule(IMessageModule<T> module);
        void RemoveModule<TM>() where TM : IMessageModule<T>;
        TM GetModule<TM>() where TM : IMessageModule<T>;
        void AddRequest(IProtocol<T> protocol, T tag, Action<IReader> response, int timeoutMilliseconds = 0, Action<Exception> onError = null);
        bool ValidatePacketSize(int size);
    }
}

