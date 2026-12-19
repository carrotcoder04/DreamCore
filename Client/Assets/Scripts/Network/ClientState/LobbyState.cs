using System.Threading.Tasks;
using Network.Callback;
using Network.Models;

namespace Network.ClientState
{
    /// <summary>
    /// State khi đã vào game. Dự án thật thay bằng state riêng (SelectCharacter, AllMaps, Combat...).
    /// </summary>
    public class LobbyState : IClientState
    {
        private IAuthCallback authCallback;

        public LobbyState(IAuthCallback authCallback)
        {
            this.authCallback = authCallback;
        }

        public void OnEnter()
        {
        }

        public void Handle(Message<MessageTag> message)
        {
        }

        public void OnLeave()
        {
        }

        public MessageState State => MessageState.LobbyState;

        public async Task<UserInfo[]> GetOnlinePlayers()
        {
            var result = await Client.Instance.MemRequestAsync<OnlinePlayers, Empty>(MessageTag.GetOnlinePlayers, Empty.Instance);
            return result.Players;
        }

        /// <summary>Rời game, quay về AuthState (vẫn đăng nhập).</summary>
        public async Task<Result> LeaveLobby()
        {
            var client = Client.Instance;
            var result = await client.MemRequestAsync<Result, Empty>(MessageTag.LeaveLobby, Empty.Instance);
            if (result.Success)
            {
                client.OnLeaveGame();
                client.ChangeState(new AuthState(authCallback));
            }
            return result;
        }
    }
}
