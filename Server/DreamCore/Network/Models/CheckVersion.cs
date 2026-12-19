using MemoryPack;

namespace DreamCore.Network.Models;

[MemoryPackable]
public partial class CheckVersion
{
    public string Version { get; set; } = string.Empty;
}
