using System;
using System.Collections.Generic;

namespace Network.Extensions
{
    public static class SenderUtils2
    {
        public static void Send<T, V>(this ISender<T> sender, T tag, V value)
            where T : unmanaged, Enum
            where V : IMemorySerializable<V>, new()
        {
            var header = new Header<T>(tag);
            header.Length += value.ByteSize();
            var writer = new Writer(header.ByteSize() + header.Length);
            writer.Write(header);
            writer.Write(value);
            sender.Send(writer);
        }
        public static void Send<T, V>(this ISender<T> sender, T tag, IEnumerable<V> values)
            where T : unmanaged, Enum
            where V : IMemorySerializable<V>, new()
        {
            var header = new Header<T>(tag);
            header.Length += values.ByteSize();
            var writer = new Writer(header.ByteSize() + header.Length);
            writer.Write(header);
            writer.WriteArray(values);
            sender.Send(writer);
        }
    }
}
