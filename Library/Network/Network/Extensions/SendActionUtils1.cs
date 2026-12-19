using System;

namespace Network.Extensions
{
    public static class SendActionUtils1
    {
        private class NoReplyAction : ISendActionResult
        {
            public void Execute()
            {
                
            }
        }
        public static ISendActionResult NoReply<T>(this IMessageController<T> @this)
            where T : unmanaged, Enum
        {
            return new NoReplyAction();
        }
    }
}