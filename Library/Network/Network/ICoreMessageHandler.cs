using System;
using System.Linq;

namespace Network
{
    public interface ICoreMessageHandler<T> : IMessageHandler<T>
        where T : unmanaged, Enum
    {
        T[] HandleTag { get; }

        bool IsHandleTag(T tag)
        {
            return HandleTag.Contains(tag);
        }

        void OnDisconnect(IProtocol<T> protocol);
    }
}