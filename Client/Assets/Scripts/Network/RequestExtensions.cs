using System;
using System.Threading.Tasks;
using Network.Extensions.MemoryPack;

namespace Network
{
    public static class RequestExtensions
    {
        /// <summary>
        /// Giống MemRequestWait + MemRead, nhưng đọc dữ liệu NGAY trên network thread rồi mới trả về main thread.
        /// (MemRequestWait trả IReader dùng chung với network thread, đọc trễ ở main thread có thể bị lệch vị trí đọc.)
        ///   var result = await Client.Instance.MemRequestAsync&lt;LoginResult, ILogin&gt;(MessageTag.LoginRequest, login);
        /// Lưu ý: không gửi 2 request CÙNG tag cùng lúc (response khớp theo tag).
        /// </summary>
        public static Task<TResult> MemRequestAsync<TResult, TBody>(this IRequester<MessageTag> requester, MessageTag tag,
            TBody body, int timeoutMilliseconds = 20000)
        {
            var task = new TaskCompletionSource<TResult>(TaskCreationOptions.RunContinuationsAsynchronously);
            requester.AddRequest(tag, reader =>
            {
                try
                {
                    task.TrySetResult(reader.MemRead<TResult>());
                }
                catch (Exception e)
                {
                    task.TrySetException(e);
                }
            }, timeoutMilliseconds, e => task.TrySetException(e));
            requester.MemSend(tag, body);
            return task.Task;
        }
    }
}
