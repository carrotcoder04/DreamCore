using System;
using System.Linq;
using System.Reflection;

namespace Network
{
    public class ReflectionMessageControllerRouter<T> : IMessageControllerRouter<T>
        where T : unmanaged, Enum
    {
        private IMessageController<T> controller;
        private HandleReflectionMethod[] handleMethods;

        public ReflectionMessageControllerRouter(IMessageController<T> controller)
        {
            this.controller = controller;
            handleMethods = controller.GetType()
                .GetMethods(BindingFlags.Instance |
                            BindingFlags.Public |
                            BindingFlags.NonPublic)
                .Select(x => new
                {
                    Method = x,
                    Attribute = x.GetCustomAttribute<HandleTagAttribute>()
                })
                .Where(x => x.Attribute != null)
                .Select(x => new HandleReflectionMethod(x.Method, x.Attribute.Tag))
                .ToArray();
        }
        public ISendActionResult Handle(Message<T> message)
        {
            var tag = Convert.ToInt32(message.Tag);
            var method = handleMethods.FirstOrDefault(x => x.Tag == tag);
            if (method == null)
            {
                return null;
            }
            return method.Method.Invoke(controller, new object[] { message.Reader }) as ISendActionResult;
        }
    }
}
