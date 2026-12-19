using System.Runtime.InteropServices;

namespace Network.Extensions
{
    public static class ReaderUtils1
    {
        public static unsafe T Read<T>(this IReader @this) where T : unmanaged
        {
            var size = sizeof(T);
            var buffer = @this.GetNext(size);
            return MemoryMarshal.Read<T>(buffer);
        }
        internal static int ReadLen(this IReader @this)
        {
            return @this.Read<int>();
        }
        public static string Read(this IReader @this)
        {
            var len = @this.ReadLen();
            var buffer = @this.GetNext(len);
            return StringEncode.Encoding.GetString(buffer);
        }
        public static byte[] ReadBytes(this IReader @this)
        {
            var len = @this.ReadLen();
            var buffer = @this.GetNext(len);
            return buffer.ToArray();
        }
        public static T[] ReadArray<T>(this IReader @this) where T : unmanaged
        {
            var len = @this.ReadLen();
            T[] array = new T[len];
            for (int i = 0; i < len; i++)
            {
                array[i] = @this.Read<T>();
            }
            return array;
        }
    }
}
