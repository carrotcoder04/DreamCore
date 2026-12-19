using System;

namespace Network
{
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
    public class HandleTagAttribute : Attribute
    {
        public int Tag { get; }
        public HandleTagAttribute(int tag)
        {
            Tag = tag;
        }
    }
}