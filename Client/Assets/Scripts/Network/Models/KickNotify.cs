using MemoryPack;

namespace Network.Models
{
    [MemoryPackable]
    public partial class KickNotify
    {
        public string Message { get; set; } = string.Empty;
    }
}
