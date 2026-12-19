using MemoryPack;

namespace Network.Models
{
    [MemoryPackable]
    public partial class OnlinePlayers
    {
        public UserInfo[] Players { get; set; } = System.Array.Empty<UserInfo>();
    }
}
