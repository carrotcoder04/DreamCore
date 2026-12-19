using System.Reflection;

namespace Network
{
    public class HandleReflectionMethod
    {
        public MethodInfo Method { get; private set; }
        public int Tag { get; private set; }
        public HandleReflectionMethod(MethodInfo method, int tag)
        {
            Method = method;
            Tag = tag;
        }
    }
}