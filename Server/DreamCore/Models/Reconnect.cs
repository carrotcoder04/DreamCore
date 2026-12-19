using MemoryPack;

namespace DreamCore.Models;

[MemoryPackable]
public partial class Reconnect
{
    public int Id { get; set; }
    public string Key { get; set; } = string.Empty;
}
