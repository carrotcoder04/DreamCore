using MemoryPack;

namespace DreamCore.Network.Models;

[MemoryPackable]
public partial class OnlinePlayers
{
    public UserInfo[] Players { get; set; } = [];
}
