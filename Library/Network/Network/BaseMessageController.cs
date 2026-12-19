using System;

namespace Network
{
    public abstract class BaseMessageController<T> : IMessageController<T>
        where T : unmanaged, Enum
    {
        private IMessageControllerRouter<T> router;

        public abstract ISender<T> GetSender();
        protected abstract IMessageControllerRouter<T> UseRouter();

        private IMessageControllerRouter<T> Router
        {
            get
            {
                if (router == null)
                {
                    router = UseRouter();
                }

                return router;
            }
        }

        protected IMessageControllerRouter<T> UseNormalRouter(HandleMethod<T>[] args)
        {
            return new MessageControllerRouter<T>(this, args);
        }

        protected IMessageControllerRouter<T> UseReflectionRouter()
        {
            return new ReflectionMessageControllerRouter<T>(this);
        }
        public ISendActionResult Handle(Message<T> message)
        {
            return Router.Handle(message);
        }
        public virtual void OnEnter()
        {
        }
        public virtual void OnDisconnect(IProtocol<T> protocol)
        {
        }

        public virtual void OnLeave()
        {
        }
    }
}
