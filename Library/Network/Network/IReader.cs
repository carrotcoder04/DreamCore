using System;

namespace Network
{
    public interface IReader
    {
        Span<byte> GetNext(int length);
        void Reset();
    }
}

