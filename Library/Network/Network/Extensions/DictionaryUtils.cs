using System.Collections.Generic;

namespace Network.Extensions
{
    public static class DictionaryUtils
    {
        public static Dictionary<T, V> CreateDictionary<T,V>(T[] keys, V[] values)
        {
            Dictionary<T, V> dictionary = new Dictionary<T, V>();
            for (var i = 0; i < keys.Length; i++)
            {
                dictionary[keys[i]] = values[i];
            }
            return dictionary;
        }
    }
}