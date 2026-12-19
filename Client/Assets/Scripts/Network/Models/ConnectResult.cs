using MemoryPack;

namespace Network.Models
{
    [MemoryPackable]
    public partial class ConnectResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public int Id { get; set; }
        public string Key { get; set; } = string.Empty;
    }
}
