using System.Collections.Generic;
using Network.Callback;
using Network.ClientState;
using Network.Core;
using Network.Models;
using UnityEngine;

namespace Network.Demo
{
    /// <summary>
    /// Màn hình test nhanh bằng OnGUI (không cần dựng UI): Connect -> Đăng ký/Đăng nhập -> Vào game -> Chat.
    /// Cách dùng: tạo scene, thêm GameObject "Network" gắn NetworkManager + ReconnectManager + NetworkDemo,
    /// kéo ServerConfig vào NetworkManager, chạy server (./dev.sh server) rồi bấm Play.
    /// </summary>
    public class NetworkDemo : MonoBehaviour, IUnauthenticatedClientCallback, IAuthCallback, IChatCallback
    {
        [SerializeField] private ReconnectManager reconnectManager;
        private string username = "player1";
        private string password = "123456";
        private string chatText = "Xin chào";
        private string status = "Chưa kết nối";
        private bool authenticated;
        private readonly List<string> logs = new List<string>();
        private Vector2 scroll;

        private void OnEnable()
        {
            SessionHandler.Kicked += OnKicked;
            if (reconnectManager != null)
            {
                reconnectManager.StatusChanged += SetStatus;
            }
        }

        private void OnDisable()
        {
            SessionHandler.Kicked -= OnKicked;
            if (reconnectManager != null)
            {
                reconnectManager.StatusChanged -= SetStatus;
            }
        }

        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(10, 10, 420, Screen.height - 20), GUI.skin.box);
            GUILayout.Label($"Trạng thái: {status}");
            var client = Client.Instance;
            var state = client?.State;

            if (!authenticated)
            {
                if (GUILayout.Button("Kết nối server")) _ = NetworkManager.Instance.Connect(this);
            }
            else if (state is AuthState auth)
            {
                GUILayout.Label("Tài khoản");
                username = GUILayout.TextField(username);
                password = GUILayout.PasswordField(password, '*');
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Đăng ký")) Register(auth);
                if (GUILayout.Button("Đăng nhập")) Login(auth);
                GUILayout.EndHorizontal();
                if (client.User != null && GUILayout.Button($"Vào game ({client.User.DisplayName})")) Play(auth);
            }
            else if (state is LobbyState lobby)
            {
                GUILayout.Label($"Đang trong game: {client.User?.DisplayName}");
                chatText = GUILayout.TextField(chatText);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Gửi chat")) SendChat();
                if (GUILayout.Button("Ai đang online?")) Online(lobby);
                if (GUILayout.Button("Thoát game")) Leave(lobby);
                GUILayout.EndHorizontal();
            }

            scroll = GUILayout.BeginScrollView(scroll);
            for (var i = logs.Count - 1; i >= 0; i--) GUILayout.Label(logs[i]);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private async void Register(AuthState auth)
        {
            var result = await auth.Register(username, password);
            AddLog(result.Message);
        }

        private async void Login(AuthState auth)
        {
            await auth.Login(username, password);
        }

        private async void Play(AuthState auth)
        {
            var result = await auth.Play(this);
            AddLog(result.Success ? "Đã vào game" : result.Message);
        }

        private async void SendChat()
        {
            var result = await Client.Instance.GetHandler<ChatHandler>().Send(chatText);
            if (!result.Success) AddLog(result.Message);
        }

        private async void Online(LobbyState lobby)
        {
            var players = await lobby.GetOnlinePlayers();
            AddLog($"Online ({players.Length}): " + string.Join(", ", System.Array.ConvertAll(players, p => p.DisplayName)));
        }

        private async void Leave(LobbyState lobby)
        {
            var result = await lobby.LeaveLobby();
            AddLog(result.Success ? "Đã thoát game" : result.Message);
        }

        // ---------- IUnauthenticatedClientCallback ----------
        public void OnConnectResult(ConnectResult connectResult)
        {
            SetStatus(connectResult.Message);
        }

        public void OnCheckVersionResult(CheckVersionResult result)
        {
            SetStatus(result.Message);
            if (!result.Success) return;
            authenticated = true;
            Client.Instance.ChangeState(new AuthState(this));
        }

        public void OnDisconnect()
        {
            // Chỉ chạy khi rớt mạng trước lúc xác thực xong. Sau đó ReconnectManager lo.
            authenticated = false;
            SetStatus("Mất kết nối");
        }

        public void OnReconnectResult(Result result)
        {
        }

        // ---------- IAuthCallback ----------
        public void OnLoginResult(LoginResult result)
        {
            AddLog(result.Message);
        }

        // ---------- IChatCallback ----------
        public void OnChatMessage(ChatMessage message)
        {
            AddLog($"[{message.DisplayName}] {message.Text}");
        }

        private void OnKicked(KickNotify notify)
        {
            AddLog(notify.Message);
            Client.Instance.ChangeState(new AuthState(this));
        }

        private void SetStatus(string text)
        {
            status = text;
        }

        private void AddLog(string text)
        {
            logs.Add(text);
            if (logs.Count > 50) logs.RemoveAt(0);
        }
    }
}
