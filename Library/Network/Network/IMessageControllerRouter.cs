using System;

namespace Network
{
    public interface IMessageControllerRouter<T>
        where T : unmanaged, Enum
    {
        ISendActionResult Handle(Message<T> message);
    }
}
