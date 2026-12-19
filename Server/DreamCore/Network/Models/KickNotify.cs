using MemoryPack;

namespace DreamCore.Network.Models;

[MemoryPackable]
public partial class KickNotify
{
    public string Message { get; set; } = string.Empty;
}
