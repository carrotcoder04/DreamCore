using System.Runtime.InteropServices;
using DreamCore.Models;
using DreamCore.Network;
using DreamCore.Network.Models;

namespace DreamCore.Tests;

[Collection("Server")]
public class NetworkTests(ServerFixture server)
{
    private static string NewUser() => "u" + Guid.NewGuid().ToString("N")[..12];

    private async Task<TestClient> InLobby(string username)
    {
        var client = await TestClient.ConnectAsync(server.TcpPort);
        var login = await client.RegisterAndLogin(username);
        Assert.True(login.Success, login.Message);
        var play = await client.Request<PlayResult, Empty>(MessageTag.PlayRequest, new Empty());
        Assert.True(play.Success, play.Message);
        return client;
    }

    [Fact]
    public async Task Connect_ReturnsIdAndKey_ThenCheckVersion()
    {
        using var client = await TestClient.OpenAsync(server.TcpPort);
        var connect = await client.SendAndWait<ConnectResult>(MessageTag.Connect, MessageTag.ConnectResult);
        Assert.True(connect.Success);
        Assert.Equal(20, connect.Key.Length);

        var check = await client.SendAndWait<CheckVersionResult>(MessageTag.CheckVersion, MessageTag.CheckVersionResult,
            new CheckVersion { Version = ServerFixture.Version });
        Assert.True(check.Success, check.Message);
    }

    [Fact]
    public async Task CheckVersion_WrongVersion_IsRejected()
    {
        using var client = await TestClient.OpenAsync(server.TcpPort);
        await client.SendAndWait<ConnectResult>(MessageTag.Connect, MessageTag.ConnectResult);
        var check = await client.SendAndWait<CheckVersionResult>(MessageTag.CheckVersion, MessageTag.CheckVersionResult,
            new CheckVersion { Version = "apk_v0.0.1" });
        Assert.False(check.Success);
    }

    [Fact]
    public async Task Register_Login_Play_GetOnlinePlayers()
    {
        var username = NewUser();
        using var client = await TestClient.ConnectAsync(server.TcpPort);
        var login = await client.RegisterAndLogin(username);
        Assert.True(login.Success, login.Message);
        Assert.Equal(username, login.User!.DisplayName);
        Assert.Equal(SignInProvider.UsernamePassword, login.Provider);

        var play = await client.Request<PlayResult, Empty>(MessageTag.PlayRequest, new Empty());
        Assert.True(play.Success, play.Message);

        var online = await client.Request<OnlinePlayers, Empty>(MessageTag.GetOnlinePlayers, new Empty());
        Assert.Contains(online.Players, x => x.DisplayName == username);
    }

    [Fact]
    public async Task Login_WrongPassword_Fails_And_DuplicateRegister_Fails()
    {
        var username = NewUser();
        using var client = await TestClient.ConnectAsync(server.TcpPort);
        var register = await client.Request<RegisterResult, RegisterRequest>(MessageTag.RegisterRequest,
            new RegisterRequest { Username = username, Password = "secret123" });
        Assert.True(register.Success, register.Message);

        var again = await client.Request<RegisterResult, RegisterRequest>(MessageTag.RegisterRequest,
            new RegisterRequest { Username = username, Password = "secret123" });
        Assert.False(again.Success);

        var wrong = await client.Login(username, "wrongpass");
        Assert.False(wrong.Success);

        var shortName = await client.Request<RegisterResult, RegisterRequest>(MessageTag.RegisterRequest,
            new RegisterRequest { Username = "ab", Password = "secret123" });
        Assert.False(shortName.Success);
    }

    [Fact]
    public async Task Play_BeforeLogin_Fails()
    {
        using var client = await TestClient.ConnectAsync(server.TcpPort);
        var play = await client.Request<PlayResult, Empty>(MessageTag.PlayRequest, new Empty());
        Assert.False(play.Success);
    }

    [Fact]
    public async Task Chat_IsBroadcastToEveryoneInGame()
    {
        using var a = await InLobby(NewUser());
        using var b = await InLobby(NewUser());

        var sent = await a.Request<Result, ChatSend>(MessageTag.ChatSend, new ChatSend { Text = "xin chào" });
        Assert.True(sent.Success, sent.Message);

        var received = await b.NextPush<ChatMessage>();
        Assert.Equal("xin chào", received.Text);
        var echo = await a.NextPush<ChatMessage>();
        Assert.Equal("xin chào", echo.Text);
    }

    [Fact]
    public async Task Chat_BeforePlay_IsIgnored_And_EmptyIsRejected()
    {
        using var lobby = await InLobby(NewUser());
        var empty = await lobby.Request<Result, ChatSend>(MessageTag.ChatSend, new ChatSend { Text = "   " });
        Assert.False(empty.Success);

        using var notInGame = await TestClient.ConnectAsync(server.TcpPort);
        await Assert.ThrowsAsync<TimeoutException>(() =>
            notInGame.MemRequestWait(MessageTag.ChatSend, new ChatSend { Text = "hi" }, 1000));
    }

    [Fact]
    public async Task LoginOnSecondDevice_KicksFirst()
    {
        var username = NewUser();
        using var first = await InLobby(username);
        using var second = await TestClient.ConnectAsync(server.TcpPort);
        var login = await second.Login(username);
        Assert.True(login.Success, login.Message);

        var kick = await first.NextPush<KickNotify>();
        Assert.False(string.IsNullOrEmpty(kick.Message));
        // Phiên cũ đã về AuthState: Play phải báo chưa đăng nhập.
        var play = await first.Request<PlayResult, Empty>(MessageTag.PlayRequest, new Empty());
        Assert.False(play.Success);
    }

    [Fact]
    public async Task Reconnect_WithIdAndKey_ResumesSession()
    {
        var username = NewUser();
        var first = await InLobby(username);
        var identity = first.Connection!;
        first.Dispose();
        await WaitUntil(() => TcpServer.Instance.GetClientsDisconnected().Any(x => x.Id == identity.Id));

        using var second = await TestClient.OpenAsync(server.TcpPort);
        var reconnect = await second.SendAndWait<Result>(MessageTag.Reconnect, MessageTag.ReconnectResult,
            new Reconnect { Id = identity.Id, Key = identity.Key });
        Assert.True(reconnect.Success, reconnect.Message);

        // Vẫn đang ở LobbyState: chat được ngay, không cần login lại.
        var sent = await second.Request<Result, ChatSend>(MessageTag.ChatSend, new ChatSend { Text = "đã quay lại" });
        Assert.True(sent.Success, sent.Message);
        Assert.Contains(TcpServer.Instance.GetClientsOnline(), x => x.Id == identity.Id);
    }

    [Fact]
    public async Task Reconnect_WrongKey_Fails()
    {
        using var first = await TestClient.ConnectAsync(server.TcpPort);
        using var second = await TestClient.OpenAsync(server.TcpPort);
        var reconnect = await second.SendAndWait<Result>(MessageTag.Reconnect, MessageTag.ReconnectResult,
            new Reconnect { Id = first.Connection!.Id, Key = "sai-key" });
        Assert.False(reconnect.Success);
    }

    [Fact]
    public async Task OversizedPacket_BeforeAuth_Disconnects()
    {
        using var native = new System.Net.Sockets.TcpClient();
        await native.ConnectAsync("127.0.0.1", server.TcpPort);
        var stream = native.GetStream();
        // Header báo thân gói 5000 byte (> giới hạn 1024 trước khi xác thực). Lấy byte đúng layout của Library.
        var header = new Header<MessageTag>(MessageTag.Connect, 5000);
        var bytes = MemoryMarshal.AsBytes(MemoryMarshal.CreateSpan(ref header, 1)).ToArray();
        await stream.WriteAsync(bytes);
        var buffer = new byte[16];
        // < 5 giây để không lẫn với timeout ConnectState.
        using var cts = new CancellationTokenSource(3000);
        var read = await stream.ReadAsync(buffer, cts.Token);
        Assert.Equal(0, read);
    }

    [Fact]
    public async Task HttpStatus_ReturnsOnlineCount()
    {
        using var http = new HttpClient();
        var response = await http.GetAsync($"{server.WebUrl}/api/status");
        Assert.True(response.IsSuccessStatusCode);
        Assert.Contains("online", await response.Content.ReadAsStringAsync());
    }

    private static async Task WaitUntil(Func<bool> condition, int timeoutMs = 5000)
    {
        var until = DateTime.UtcNow.AddMilliseconds(timeoutMs);
        while (!condition())
        {
            if (DateTime.UtcNow > until) throw new TimeoutException();
            await Task.Delay(20);
        }
    }
}
