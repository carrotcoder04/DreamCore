using MemoryPack;

namespace DreamCore.Network.Models;

[MemoryPackable]
public partial class ChatSend
{
    public string Text { get; set; } = string.Empty;
}
