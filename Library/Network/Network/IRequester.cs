using System;

namespace Network
{
    public interface IRequester<T> : ISender<T> 
        where T : unmanaged,Enum
    {
        void AddRequest(T tag, Action<IReader> response, int timeoutMilliseconds = 0, Action<Exception> onError = null);
    }
}