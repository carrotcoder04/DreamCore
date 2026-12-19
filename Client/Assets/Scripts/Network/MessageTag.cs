namespace Network
{
    /// <summary>
    /// Mã gói tin. PHẢI giống hệt file MessageTag.cs bên server (Server/DreamCore/Network/MessageTag.cs).
    /// Quy ước giống MTS: request và response dùng CHUNG một tag (client MemRequestWait(tag) - server MemSend(tag)).
    /// Không đổi số của tag đã phát hành, chỉ thêm mới.
    /// </summary>
    public enum MessageTag
    {
        // ---- Kết nối (UnauthenticatedClient) 1-99 ----
        Connect = 1,
        ConnectResult = 2,
        CheckVersion = 3,
        CheckVersionResult = 4,
        Reconnect = 5,
        ReconnectResult = 6,

        // ---- Phiên (SessionHandler) ----
        Ping = 10,
        Pong = 11,
        Kick = 12,

        // ---- AuthState 100-199 ----
        RegisterRequest = 100,
        LoginRequest = 101,
        LogoutRequest = 102,
        PlayRequest = 103,

        // ---- LobbyState 200-299 ----
        GetOnlinePlayers = 200,
        LeaveLobby = 201,

        // ---- ChatHandler 300-399 ----
        ChatSend = 300,
        ChatMessage = 301,

        // ---- Game của từng dự án: từ 1000 ----
    }
}
