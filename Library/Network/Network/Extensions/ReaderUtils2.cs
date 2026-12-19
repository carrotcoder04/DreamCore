namespace Network.Extensions
{
    public static class ReaderUtils2
    {
        public static T Read<T>(this IReader @this) where T : IMemorySerializable<T>, new()
        {
            var value = new T();
            value.Deserialize(@this, ref value);
            return value;
        }
        public static T[] ReadArray<T>(this IReader @this) where T : IMemorySerializable<T>, new()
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
