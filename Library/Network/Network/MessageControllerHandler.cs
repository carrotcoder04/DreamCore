using System;
using System.Collections.Generic;
using System.Linq;

namespace Network
{
    public class MessageControllerHandler<T> : IMessageModule<T>
        where T : unmanaged, Enum
    {
        public IClient<T> Client { get; private set; }
        private List<IMessageController<T>> controllers = new List<IMessageController<T>>();
        void IMessageModule<T>.OnAddTo(IClient<T> client)
        {
            Client = client;
        }

        void IMessageModule<T>.OnRemove(IClient<T> client)
        {
            Client = null;
        }

        void IMessageModule<T>.HandleMessage(Message<T> message)
        {
            IMessageController<T>[] currentControllers;
            lock (controllers)
            {
                currentControllers = controllers.ToArray();
            }

            foreach (var controller in currentControllers)
            {
                var result = controller.Handle(message);
                if (result != null)
                {
                    result.Execute();
                    break;
                }
            }
        }

        public virtual void OnDisconnect(IProtocol<T> protocol)
        {
            IMessageController<T>[] currentControllers;
            lock (controllers)
            {
                currentControllers = controllers.ToArray();
            }

            foreach (var controller in currentControllers)
            {
                controller.OnDisconnect(protocol);
            }
        }

        public void AddController(IMessageController<T> controller)
        {
            lock (controllers)
            {
                controllers.Add(controller);
            }

            controller.OnEnter();
        }

        public TC GetController<TC>() where TC : IMessageController<T>
        {
            lock (controllers)
            {
                return (TC)controllers.FirstOrDefault(x => x is TC);
            }
        }

        public void RemoveController(IMessageController<T> controller)
        {
            var removed = false;
            lock (controllers)
            {
                removed = controllers.Remove(controller);
            }

            if (removed)
            {
                controller.OnLeave();
            }
        }

        public void RemoveController<TC>() where TC : IMessageController<T>
        {
            IMessageController<T> removedController = null;
            lock (controllers)
            {
                for (int i = 0; i < controllers.Count; i++)
                {
                    var controller = controllers[i];
                    if (controller is TC)
                    {
                        removedController = controller;
                        controllers.RemoveAt(i);
                        break;
                    }
                }
            }

            removedController?.OnLeave();
        }
    }
}
