using System;

namespace Network
{
    public class Request<T> where T : unmanaged, Enum
    {
        public IProtocol<T> Protocol { get; private set; }
        public T Tag { get; private set; }
        public Action<IReader> Response { get; private set; }
        public Action<Exception> Error { get; private set; }

        public Request(IProtocol<T> protocol, T tag, Action<IReader> response, Action<Exception> onError = null)
        {
            Protocol = protocol;
            Tag = tag;
            Response = response;
            Error = onError;
        }

        public void Invoke(IReader reader)
        {
            Response?.Invoke(reader);
        }

        public void Throw(Exception exception)
        {
            Error?.Invoke(exception);
        }
    }
}
