using System;

namespace Network
{
    public class Message<T>
        where T: unmanaged,Enum
    {
        public T Tag { get; private set; }
        public IReader Reader { get; private set; }
        public IProtocol<T> Protocol { get; private set; }
        public Message(T tag, IReader reader, IProtocol<T> protocol)
        {
            Tag = tag;
            Reader = reader;
            Protocol = protocol;
        }
    }
}
