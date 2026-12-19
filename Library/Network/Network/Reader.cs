using System;

namespace Network
{
    public class Reader : IReader
    {
        private readonly byte[] buffer;
        private int position;
        public Reader(byte[] buffer)
        {
            this.buffer = buffer; 
        }
        public Reader(Span<byte> buffer)
        {
            this.buffer = buffer.ToArray();
        }
        public Span<byte> GetNext(int len)
        {
            var span = buffer.AsSpan(position, len);
            position += len;
            return span;
        }
        public void Reset()
        {
            position = 0;
        }
    }
}