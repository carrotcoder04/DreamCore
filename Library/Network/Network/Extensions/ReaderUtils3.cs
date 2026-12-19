namespace Network.Extensions
{
    public static class ReaderUtils3 
    {
        public static string[] ReadArray(this IReader @this)
        {
            var len = @this.ReadLen();
            string[] array = new string[len];
            for (int i = 0; i < len; i++)
            {
                array[i] = @this.Read();
            }
            return array;
        }
    }
}