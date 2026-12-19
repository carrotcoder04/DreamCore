using DreamCore.Models;
using MemoryPack;

namespace DreamCore.Network.Models;

/// <summary>
/// Các kiểu đăng nhập (union MemoryPack). Thêm kiểu mới (Google, Guest...): tạo class : ILogin
/// rồi thêm [MemoryPackUnion(số mới, typeof(...))] ở CẢ server và Unity, cùng số.
/// Bên server mỗi kiểu tự chứa logic Login (giống MTS), bên Unity chỉ có dữ liệu.
/// </summary>
[MemoryPackable]
[MemoryPackUnion(0, typeof(LoginWithUsernamePassword))]
public partial interface ILogin
{
    SignInProvider GetSignInProvider();
    Task<(LoginResult Result, UserData User)> Login(Client client);
}
