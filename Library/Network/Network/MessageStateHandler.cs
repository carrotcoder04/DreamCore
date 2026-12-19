using System;

namespace Network
{
    public class MessageStateHandler<TTag,TState> : IMessageModule<TTag>
        where TTag : unmanaged, Enum
        where TState : unmanaged, Enum
    {
        public IClient<TTag> Client { get; private set; }
        public IMessageState<TTag,TState> State { get; private set; }
        public void ChangeState(IMessageState<TTag, TState> state)
        {
            State?.OnLeave();
            State = state;
            State?.OnEnter();
        }
        void IMessageModule<TTag>.HandleMessage(Message<TTag> message)
        {
            State?.Handle(message);
        }

        public virtual void OnDisconnect(IProtocol<TTag> protocol)
        {
        }

        void IMessageModule<TTag>.OnAddTo(IClient<TTag> client)
        {
            Client = client;
        }
        void IMessageModule<TTag>.OnRemove(IClient<TTag> client)
        {
            Client = null;
        }
    }
}
