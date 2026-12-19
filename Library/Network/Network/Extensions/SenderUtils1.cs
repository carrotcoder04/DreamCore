using System;
using System.Collections.Generic;
using System.Linq;

namespace Network.Extensions
{
    public static class SenderUtils1
    {
        public static void Send<T>(this ISender<T> sender,T tag) 
            where T : unmanaged,Enum
        {
            var header = new Header<T>(tag);
            var writer = new Writer(header.ByteSize() + header.Length);
            writer.Write(header);
            sender.Send(writer);
        }
        public static void Send<T>(this ISender<T> sender, T tag, string value)
            where T : unmanaged, Enum
        {
            var header = new Header<T>(tag);
            header.Length += value.ByteSize();
            var writer = new Writer(header.ByteSize() + header.Length);
            writer.Write(header);
            writer.Write(value);
            sender.Send(writer);
        }
        public static void Send<T>(this ISender<T> sender, T tag, IEnumerable<string> values)
            where T : unmanaged, Enum
        {
            var header = new Header<T>(tag);
            var enumerable = values as string[] ?? values.ToArray();
            header.Length += enumerable.ByteSize();
            var writer = new Writer(header.ByteSize() + header.Length);
            writer.Write(header);
            writer.WriteArray(enumerable);
            sender.Send(writer);
        }
        public static void Send<T,V>(this ISender<T> sender,T tag,V value) 
            where T : unmanaged, Enum
            where V : unmanaged
        {
            var header = new Header<T>(tag);
            header.Length += value.ByteSize();
            var writer = new Writer(header.ByteSize() + header.Length);
            writer.Write(header);
            writer.Write(value);
            sender.Send(writer);
        }
        public static void Send<T,V>(this ISender<T> sender, T tag, IEnumerable<V> values)
            where T : unmanaged, Enum
            where V : unmanaged
        {
            var header = new Header<T>(tag);
            var enumerable = values as V[] ?? values.ToArray();
            header.Length += enumerable.ByteSize();
            var writer = new Writer(header.ByteSize() + header.Length);
            writer.Write(header);
            writer.WriteArray(enumerable);
            sender.Send(writer);
        }

        public static void Send<T>(this ISender<T> sender,IWriter writer)
            where T : unmanaged, Enum
        {
            sender.Send(writer.GetData());
        }
    }
}
