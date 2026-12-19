using System.Collections.Generic;
using System.Linq;

namespace Network.Extensions
{
    public static unsafe class MemoryUtils1
    {
        public static int ByteSize<T>(this T value) where T : unmanaged
        {
            return sizeof(T);
        }
        public static int ByteSize(this string value)
        {
            var size = StringEncode.Encoding.GetByteCount(value);
            return 4 + size;
        }
        public static int ByteSize<T>(this IEnumerable<T> values) where T : unmanaged
        {
            var count = values.Count();
            return 4 + count * sizeof(T);
        }
    }
}
