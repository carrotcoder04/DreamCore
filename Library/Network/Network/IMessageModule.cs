using System;

namespace Network
{
    public interface IMessageModule<T>
        where T : unmanaged, Enum
    {
        IClient<T> Client { get; }
        void OnAddTo(IClient<T> client);
        void OnRemove(IClient<T> client);
        void HandleMessage(Message<T> message);
        void OnDisconnect(IProtocol<T> protocol);
    }
}
