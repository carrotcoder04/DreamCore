using MemoryPack;

namespace Network.Models
{
    [MemoryPackable]
    public partial class UserInfo
    {
        public int Id { get; set; }
        public string DisplayName { get; set; } = string.Empty;
    }
}
