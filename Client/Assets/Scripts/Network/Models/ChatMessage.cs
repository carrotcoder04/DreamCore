using MemoryPack;

namespace Network.Models
{
    [MemoryPackable]
    public partial class ChatMessage
    {
        public int UserId { get; set; }
        public string DisplayName { get; set; } = string.Empty;
        public string Text { get; set; } = string.Empty;
        public long Time { get; set; }
    }
}
