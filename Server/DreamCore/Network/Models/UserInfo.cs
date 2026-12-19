using DreamCore.Models;
using MemoryPack;

namespace DreamCore.Network.Models;

/// <summary>
/// Thông tin người chơi gửi xuống client (không gửi thẳng entity DB).
/// </summary>
[MemoryPackable]
public partial class UserInfo
{
    public int Id { get; set; }
    public string DisplayName { get; set; } = string.Empty;

    [MemoryPackConstructor]
    public UserInfo()
    {
    }

    public UserInfo(UserData user)
    {
        Id = user.Id;
        DisplayName = user.DisplayName;
    }
}
