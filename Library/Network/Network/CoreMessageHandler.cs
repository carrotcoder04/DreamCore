using System;
using System.Collections.Generic;
using System.Linq;

namespace Network
{
    public class CoreMessageHandler<T> : IMessageModule<T>
        where T : unmanaged, Enum
    {
        public IClient<T> Client { get;private set; }
        private List<ICoreMessageHandler<T>> handlers = new List<ICoreMessageHandler<T>>();

        void IMessageModule<T>.HandleMessage(Message<T> message)
        {
            ICoreMessageHandler<T>[] currentHandlers;
            lock (handlers)
            {
                currentHandlers = handlers.ToArray();
            }

            var tag = message.Tag;
            foreach (var handler in currentHandlers)
            {
                if(handler.IsHandleTag(tag))
                {
                    handler.Handle(message);
                    return;
                }
            }
        }
        public virtual void OnDisconnect(IProtocol<T> protocol)
        {
            ICoreMessageHandler<T>[] currentHandlers;
            lock (handlers)
            {
                currentHandlers = handlers.ToArray();
            }
            foreach (var handler in currentHandlers)
            {
                handler.OnDisconnect(protocol);
            }
        }
        public void AddHandler(ICoreMessageHandler<T> handler)
        {
            lock (handlers)
            {
                handlers.Add(handler);
            }
            handler.OnEnter();
        }
        public TH GetHandler<TH>() where TH : ICoreMessageHandler<T>
        {
            lock (handlers)
            {
                return (TH)handlers.FirstOrDefault(x => x is TH);
            }
        }
        public void RemoveHandler(ICoreMessageHandler<T> handler)
        {
            bool removed = false;
            lock (handlers)
            {
                removed = handlers.Remove(handler);
            }
            if (removed)
            {
                handler.OnLeave();
            }
        }
        public void RemoveHandler<TH>() where TH : ICoreMessageHandler<T>
        {
            ICoreMessageHandler<T> removedHandler = null;
            lock (handlers)
            {
                for (int i = 0; i < handlers.Count; i++)
                {
                    var handler = handlers[i];
                    if (handler is TH)
                    {
                        removedHandler = handler;
                        handlers.RemoveAt(i);
                        break;
                    }
                }
            }
            removedHandler?.OnLeave();
        }
        void IMessageModule<T>.OnAddTo(IClient<T> client)
        {
            Client = client;
        }
        void IMessageModule<T>.OnRemove(IClient<T> client)
        {
            Client = null;
        }
    }
}
