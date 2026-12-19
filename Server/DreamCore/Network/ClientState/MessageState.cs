namespace DreamCore.Network.ClientState;

/// <summary>
/// Mỗi state của Client có 1 giá trị ở đây. Thêm state mới: thêm giá trị + tạo class : IClientState.
/// </summary>
public enum MessageState
{
    AuthState,
    LobbyState,
}
