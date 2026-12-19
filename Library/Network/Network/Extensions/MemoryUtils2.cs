using System.Collections.Generic;
using System.Linq;

namespace Network.Extensions
{
    public static class MemoryUtils2
    {
        public static int ByteSize<T>(this IEnumerable<T> values) where T : IMemorySerializable
        {
            return 4 + values.Sum(v => v.ByteSize());
        }
        public static int ByteSize(this IEnumerable<string> values)
        {
            return 4 + values.Sum(v => v.ByteSize());
        }
    }
}

