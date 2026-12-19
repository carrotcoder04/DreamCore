using System.Threading.Tasks;
using Network.Callback;
using Network.Models;

namespace Network.ClientState
{
    /// <summary>
    /// Sau khi CheckVersion hợp lệ. Gọi các hàm async từ UI (main thread):
    ///   var result = await authState.Login("user", "pass");
    /// Kết quả trả về sau await đã ở main thread (Unity SynchronizationContext).
    /// </summary>
    public class AuthState : IClientState
    {
        private IAuthCallback callback;

        /// <param name="callback">Có thể null.</param>
        public AuthState(IAuthCallback callback)
        {
            this.callback = callback;
        }

        public void OnEnter()
        {
        }

        public void Handle(Message<MessageTag> message)
        {
            // Server không chủ động gửi gì trong AuthState. Response của request đã được MemRequestWait nhận.
        }

        public void OnLeave()
        {
        }

        public MessageState State => MessageState.AuthState;

        public async Task<RegisterResult> Register(string username, string password)
        {
            var request = new RegisterRequest() { Username = username, Password = password };
            return await Client.Instance.MemRequestAsync<RegisterResult, RegisterRequest>(MessageTag.RegisterRequest, request);
        }

        public async Task<LoginResult> Login(ILogin loginRequest)
        {
            var result = await Client.Instance.MemRequestAsync<LoginResult, ILogin>(MessageTag.LoginRequest, loginRequest);
            if (result.Success)
            {
                Client.Instance.SetUser(result.User);
            }
            callback?.OnLoginResult(result);
            return result;
        }

        public Task<LoginResult> Login(string username, string password)
        {
            ILogin login = new LoginWithUsernamePassword() { Username = username, Password = password };
            return Login(login);
        }

        public async Task<LogoutResult> Logout()
        {
            var result = await Client.Instance.MemRequestAsync<LogoutResult, Empty>(MessageTag.LogoutRequest, Empty.Instance);
            if (result.Success)
            {
                Client.Instance.SetUser(null);
            }
            return result;
        }

        /// <summary>Vào game. Thành công thì chuyển sang LobbyState và bật các core handler gameplay.</summary>
        public async Task<PlayResult> Play(IChatCallback chatCallback)
        {
            var client = Client.Instance;
            var result = await client.MemRequestAsync<PlayResult, Empty>(MessageTag.PlayRequest, Empty.Instance);
            if (result.Success)
            {
                client.ChangeState(new LobbyState(callback));
                client.OnEnterGame();
                client.GetHandler<Core.ChatHandler>().SetCallback(chatCallback);
            }
            return result;
        }
    }
}
