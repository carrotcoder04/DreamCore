using MemoryPack;

namespace Network.Models
{
    [MemoryPackable]
    public partial class LoginResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public UserInfo User { get; set; }
        public string AccountAlias { get; set; } = string.Empty;
        public SignInProvider Provider { get; set; }
    }
}
