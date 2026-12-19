using MemoryPack;

namespace Network.Models
{
    /// <summary>
    /// Các kiểu đăng nhập (union MemoryPack). Số union PHẢI giống bên server (Server/DreamCore/Network/Models/ILogin.cs).
    /// </summary>
    [MemoryPackable]
    [MemoryPackUnion(0, typeof(LoginWithUsernamePassword))]
    public partial interface ILogin
    {
        SignInProvider GetSignInProvider();
    }
}
