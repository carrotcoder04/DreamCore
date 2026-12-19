using System;

namespace Network
{
    public class Writer : IWriter
    {
        public byte[] Buffer { get; private set; }
        private int position;
        public Writer(int length)
        {
            Buffer = new byte[length];
        }
        public Span<byte> GetNext(int length)
        {
            var span = Buffer.AsSpan(position,length);
            position += length;
            return span;
        }

        public Span<byte> GetData()
        {
            var span = Buffer.AsSpan(0, position);
            return span;
        }
    }
}
