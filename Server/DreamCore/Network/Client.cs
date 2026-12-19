using DreamCore.Models;
using DreamCore.Network.ClientState;
using DreamCore.Network.Core;
using DreamCore.Network.Models;
using Serilog;

namespace DreamCore.Network;

/// <summary>
/// Kết nối đã qua Connect + CheckVersion. Sống qua rớt mạng: khi mất kết nối, Client nằm trong
/// TcpServer.disconnectedClients 5 phút, client Unity gửi Reconnect{Id, Key} để gắn socket mới vào.
///
/// Hai module xử lý gói tin (giống MTS):
///   - stateModule  (MessageStateHandler): đúng 1 state tại 1 thời điểm (AuthState -> LobbyState -> ...)
///   - CoreModule   (CoreMessageHandler) : nhiều handler chạy song song, không phụ thuộc state (Session, Chat...)
/// </summary>
public class Client : ClientConnection, IRequester<MessageTag>
{
    public int Id { get; private set; }
    public string Key { get; private set; }
    private readonly MessageStateHandler stateModule;
    public CoreMessageHandler<MessageTag> CoreModule { get; private set; }
    public UserData? UserData { get; private set; }
    public IMessageState<MessageTag, MessageState>? ClientState => stateModule.State;
    public object StateLock { get; } = new();
    private readonly SemaphoreSlim saveLock = new(1, 1);
    private bool isDirty;

    public event Action OnReconnectedSuccess
    {
        add => TcpClient.ReconnectedSuccess += value;
        remove => TcpClient.ReconnectedSuccess -= value;
    }
    public event Action<Client>? OnOtherClientLogin;
    public event Action<Client>? OnLogout;
    public event Action<Client>? OnDisconnectedSessionExpired;
    public event Action<Client>? OnSessionReconnected;

    public Client(UnauthenticatedClient client)
    {
        Id = client.Id;
        Key = client.Key;
        var tcpClient = client.TcpClient;
        client.TransferProtocol(tcpClient, this);
        TcpClient = tcpClient;
        CoreModule = new CoreMessageHandler<MessageTag>();
        CoreModule.RemoveHandler<SessionHandler>();
        CoreModule.AddHandler(new SessionHandler(this));
        stateModule = new MessageStateHandler();
        AddModule(CoreModule);
        AddModule(stateModule);
        Task.Run(Save);
    }

    // Lưu định kỳ 10 giây/lần (chỉ khi có thay đổi). Đánh dấu thay đổi bằng MarkDirty().
    private async Task Save()
    {
        var interval = TimeSpan.FromSeconds(10);
        while (TcpClient.IsConnected)
        {
            await Task.Delay(interval);
            await SaveChanges();
        }
    }

    public void ChangeState(IClientState state)
    {
        stateModule.ChangeState(state);
    }

    public bool IsLoggedIn()
    {
        return UserData != null;
    }

    public bool IsInGame()
    {
        return stateModule.State is LobbyState;
    }

    public void SetUserData(UserData? userData)
    {
        UserData = userData;
    }

    public void MarkDirty()
    {
        isDirty = true;
    }

    public TH? GetHandler<TH>() where TH : IClientHandler
    {
        return CoreModule.GetHandler<TH>();
    }

    /// <summary>
    /// Gọi khi vào game (PlayRequest thành công). Đăng ký các core handler cần cho gameplay ở đây.
    /// </summary>
    public void OnEnterGame()
    {
        var module = CoreModule;
        module.RemoveHandler<ChatHandler>();
        module.AddHandler(new ChatHandler(this));
        // Thêm handler mới:
        // module.RemoveHandler<InventoryHandler>();
        // module.AddHandler(new InventoryHandler(this));
    }

    /// <summary>
    /// Gọi khi rời game (về AuthState). Gỡ các handler đã thêm ở OnEnterGame.
    /// </summary>
    public void OnLeaveGame()
    {
        CoreModule.RemoveHandler<ChatHandler>();
    }

    protected override void OnError(IProtocol<MessageTag> protocol, Exception ex)
    {
        Log.Error(ex, "Client protocol error; ClientId={ClientId}, UserId={UserId}", Id, UserData?.Id);
        // Gói quá lớn: phần thân còn trong stream, đọc tiếp sẽ lệch header -> ngắt.
        if (ex is InvalidPacketSizeException)
        {
            protocol.Disconnect();
        }
    }

    protected override async void OnDisconnected(IProtocol<MessageTag> protocol)
    {
        try
        {
            await SaveChanges();
            await TcpServer.Instance.Remove(this);
        }
        catch (Exception e)
        {
            Log.Error(e, "Failed to handle client disconnect; ClientId={ClientId}, UserId={UserId}", Id, UserData?.Id);
        }
    }

    public void InvokeOtherClientLogin()
    {
        OnOtherClientLogin?.Invoke(this);
    }

    public void InvokeLogout()
    {
        OnLogout?.Invoke(this);
    }

    public void InvokeDisconnectedSessionExpired()
    {
        OnDisconnectedSessionExpired?.Invoke(this);
    }

    public void InvokeSessionReconnected()
    {
        OnSessionReconnected?.Invoke(this);
    }

    /// <summary>
    /// Đá ra màn hình đăng nhập (ví dụ tài khoản đăng nhập ở thiết bị khác). Không ngắt socket.
    /// </summary>
    public async Task ForceLogout(string message)
    {
        this.MemSend(MessageTag.Kick, new KickNotify()
        {
            Message = message,
        });
        await SaveChanges();
        lock (StateLock)
        {
            OnLeaveGame();
            SetUserData(null);
            ChangeState(new AuthState(this));
        }
    }

    public void Send(Span<byte> data)
    {
        TcpClient.Send(data);
    }

    public void AddRequest(MessageTag tag, Action<IReader> response, int timeoutMilliseconds = 0,
        Action<Exception>? onError = null)
    {
        AddRequest(TcpClient, tag, response, timeoutMilliseconds, onError);
    }

    public async Task SaveChanges()
    {
        var user = UserData;
        if (user == null || !isDirty)
        {
            return;
        }

        await saveLock.WaitAsync();
        try
        {
            isDirty = false;
            await using var db = await Program.CreateDbAsync();
            db.Users.Update(user);
            await db.SaveChangesAsync();
        }
        catch (Exception e)
        {
            isDirty = true;
            Log.Error(e, "SaveChanges failed; ClientId={ClientId}, UserId={UserId}", Id, user.Id);
        }
        finally
        {
            saveLock.Release();
        }
    }
}
