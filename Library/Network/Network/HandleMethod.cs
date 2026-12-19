using System;

namespace Network
{
    public static class HandleMethod
    {
        public static HandleMethod<T> Create<T>(T tag, Func<IReader, ISendActionResult> method)
            where T : unmanaged, Enum
        {
            return new HandleMethod<T>(tag, method);
        }
    }

    public class HandleMethod<T>
        where T : unmanaged, Enum
    {
        public Func<IReader, ISendActionResult> Method { get; private set; }
        public T Tag { get; private set; }

        public HandleMethod(T tag, Func<IReader, ISendActionResult> method)
        {
            this.Tag = tag;
            this.Method = method;
        }
    }
}