using System;
using System.Runtime.InteropServices;

namespace Network
{
    [StructLayout(LayoutKind.Auto)]
    public struct Header<T> where T: unmanaged, Enum
    {
        public T Tag { get; internal set; }
        public int Length { get; internal set; }
        public Header(T tag)
        {
            Tag = tag;
            Length = 0;
        }
        public Header(T tag, int length)
        {
            Tag = tag;
            Length = length; 
        }
    }
}
