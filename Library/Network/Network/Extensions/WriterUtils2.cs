using System.Collections.Generic;
using System.Linq;

namespace Network.Extensions
{
    public static class WriterUtils2
    {
        public static void Write<T>(this IWriter @this, T value) where T : IMemorySerializable
        {
            value.Serialize(@this);
        }
        public static void WriteArray<T>(this IWriter @this, IEnumerable<T> values) where T : IMemorySerializable
        {
            var memorySerializables = values as T[] ?? values.ToArray();
            var len = memorySerializables.Count();
            @this.WriteLen(len);
            foreach (var item in memorySerializables)
            {
                @this.Write(item);
            }
        }
    }
}
