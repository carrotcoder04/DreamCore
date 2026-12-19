using MemoryPack;

namespace DreamCore.Network.Models;

[MemoryPackable]
public partial class PlayResult : Result
{
    public UserInfo? User { get; set; }
}
