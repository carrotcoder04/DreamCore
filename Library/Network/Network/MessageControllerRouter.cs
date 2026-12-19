using System;
using System.Collections.Generic;
using System.Linq;

namespace Network
{
    public class MessageControllerRouter<T> : IMessageControllerRouter<T>
        where T : unmanaged, Enum
    {
        private IMessageController<T> controller;
        private HandleMethod<T>[] handleMethods;
        public MessageControllerRouter(IMessageController<T> controller, HandleMethod<T>[] handleMethods)
        {
            this.controller = controller;
            this.handleMethods = handleMethods;
        }
        public ISendActionResult Handle(Message<T> message)
        {
            var tag = message.Tag;
            var method = handleMethods.FirstOrDefault(x => EqualityComparer<T>.Default.Equals(x.Tag, tag));
            if (method == null)
            {
                return null;
            }
            return method.Method(message.Reader);
        }
    }
}
