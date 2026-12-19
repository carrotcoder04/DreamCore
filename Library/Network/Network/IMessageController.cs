using System;

namespace Network
{
    public interface IMessageController<T>
        where T : unmanaged, Enum
    {
        void OnEnter();
        ISender<T> GetSender();
        ISendActionResult Handle(Message<T> message);
        void OnDisconnect(IProtocol<T> protocol);
        void OnLeave();
    }
}