using MemoryPack;

namespace Network.Models
{
    /// <summary>
    /// Body rỗng cho request không cần dữ liệu (MemRequestWait luôn cần 1 body).
    /// </summary>
    [MemoryPackable]
    public partial class Empty
    {
        public static readonly Empty Instance = new Empty();
    }
}
