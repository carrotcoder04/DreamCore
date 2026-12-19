namespace Network
{
    internal static class Utils
    {
        public static unsafe int SizeOf<T>() where T : unmanaged
        {
            return sizeof(T);
        }
    }
}

