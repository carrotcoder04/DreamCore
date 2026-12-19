using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;

namespace Network.Extensions
{
    public static class WriterUtils1
    {
        public static void Write<T>(this IWriter @this, T value) where T : unmanaged
        {
            var size = value.ByteSize();
            var span = @this.GetNext(size);
            MemoryMarshal.Write(span, ref value);
        }
        internal static void WriteLen(this IWriter @this, int len)
        {
            @this.Write(len);
        }
        public static void Write(this IWriter @this, string value)
        {
            var size = StringEncode.Encoding.GetByteCount(value);
            @this.WriteLen(size);
            var span = @this.GetNext(size);
            StringEncode.Encoding.GetBytes(value, span);
        }
        public static void WriteArray(this IWriter @this, IEnumerable<string> values)
        {
            var enumerable = values as string[] ?? values.ToArray();
            var len = enumerable.Count();
            @this.WriteLen(len);
            foreach (var item in enumerable)
            {
                @this.Write(item);
            }
        }
        public static void Write(this IWriter @this, Span<byte> value)
        {
            var len = value.Length;
            @this.WriteLen(len);
            var span = @this.GetNext(len);
            value.CopyTo(span);
        }
        public static void WriteArray<T>(this IWriter @this, IEnumerable<T> values) where T : unmanaged
        {
            var enumerable = values as T[] ?? values.ToArray();
            var len = enumerable.Count();
            @this.WriteLen(len);
            foreach (var item in enumerable)
            {
                @this.Write(item);
            }
        }
    }
}
