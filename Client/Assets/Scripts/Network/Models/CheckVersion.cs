using MemoryPack;

namespace Network.Models
{
    [MemoryPackable]
    public partial class CheckVersion
    {
        public string Version { get; set; } = string.Empty;
    }
}
