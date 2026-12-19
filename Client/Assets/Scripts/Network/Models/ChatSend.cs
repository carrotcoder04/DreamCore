using MemoryPack;

namespace Network.Models
{
    [MemoryPackable]
    public partial class ChatSend
    {
        public string Text { get; set; } = string.Empty;
    }
}
