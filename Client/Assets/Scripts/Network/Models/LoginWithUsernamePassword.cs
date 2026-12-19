using MemoryPack;

namespace Network.Models
{
    [MemoryPackable]
    public partial class LoginWithUsernamePassword : ILogin
    {
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;

        public SignInProvider GetSignInProvider()
        {
            return SignInProvider.UsernamePassword;
        }
    }
}
