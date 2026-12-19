using System;

namespace Network
{
    public interface IMessageState<TTag,TState> : IMessageHandler<TTag>
        where TTag : unmanaged,Enum
        where TState : unmanaged,Enum
    {
        TState State { get; }
    }
}