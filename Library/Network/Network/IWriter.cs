using System;

namespace Network
{
    public interface IWriter
    {
        byte[] Buffer { get; }
        Span<byte> GetNext(int length);
        public Span<byte> GetData();
    }
}
