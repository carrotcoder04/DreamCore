using System;

namespace Network
{
    public interface IReceiver<T>
        where T: unmanaged, Enum
    {
        void OnMessage(T tag, IReader reader);
    }
}
