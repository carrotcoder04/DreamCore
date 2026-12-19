using DreamCore.Exceptions;
using DreamCore.Localization;
using DreamCore.Network.Models;
using Serilog;

namespace DreamCore.Network.ClientState;

/// <summary>
/// State đầu tiên sau khi CheckVersion hợp lệ: đăng ký / đăng nhập / đăng xuất / vào game.
/// </summary>
public class AuthState(Client client) : IClientState
{
    public MessageState State => MessageState.AuthState;

    public void OnEnter()
    {
    }

    // Một tài khoản chỉ online ở 1 nơi: đá phiên cũ (đang online hoặc đang chờ reconnect).
    private async Task LogoutClientOnline(int userId)
    {
        var server = TcpServer.Instance;
        var clientOnline = server.GetClientOnline(userId);
        if (clientOnline != null && clientOnline != client)
        {
            clientOnline.InvokeOtherClientLogin();
            await clientOnline.ForceLogout(Strings.OtherDeviceLogin);
            return;
        }

        var disconnectedClient = server.GetDisconnectedClientHasLogin(userId);
        if (disconnectedClient != null)
        {
            disconnectedClient.InvokeOtherClientLogin();
            await disconnectedClient.ForceLogout(Strings.OtherDeviceLogin);
            server.RemoveDisconnectClient(disconnectedClient);
        }
    }

    public void Handle(Message<MessageTag> message)
    {
        var tag = message.Tag;
        var reader = message.Reader;
        if (tag == MessageTag.RegisterRequest)
        {
            RegisterResult result = null!;
            try
            {
                var request = reader.MemRead<RegisterRequest>();
                lock (client.StateLock)
                {
                    if (client.IsLoggedIn())
                    {
                        throw new InvalidException(Strings.AlreadyLoggedIn);
                    }
                    result = request.Register().GetAwaiter().GetResult();
                }
            }
            catch (InvalidException e)
            {
                result = new RegisterResult
                {
                    Success = false,
                    Message = e.Message
                };
            }
            finally
            {
                client.MemSend(MessageTag.RegisterRequest, result);
            }
        }
        else if (tag == MessageTag.LoginRequest)
        {
            var login = reader.MemRead<ILogin>();
            LoginResult result = null!;
            try
            {
                lock (client.StateLock)
                {
                    if (client.IsLoggedIn())
                    {
                        throw new InvalidException(Strings.AlreadyLoggedIn);
                    }
                    var (loginResult, user) = login.Login(client).GetAwaiter().GetResult();
                    LogoutClientOnline(user.Id).GetAwaiter().GetResult();
                    client.SetUserData(user);
                    user.LastLogin = DateTime.UtcNow;
                    client.MarkDirty();
                    result = loginResult;
                    Log.Information("User logged in; ClientId={ClientId}, UserId={UserId}", client.Id, user.Id);
                }
            }
            catch (InvalidException e)
            {
                result = new LoginResult
                {
                    Success = false,
                    Message = e.Message
                };
            }
            finally
            {
                result.Provider = login.GetSignInProvider();
                client.MemSend(MessageTag.LoginRequest, result);
            }
        }
        else if (tag == MessageTag.LogoutRequest)
        {
            LogoutResult result = null!;
            try
            {
                lock (client.StateLock)
                {
                    if (!client.IsLoggedIn())
                    {
                        throw new InvalidException(Strings.NotLoggedIn);
                    }
                    client.SaveChanges().GetAwaiter().GetResult();
                    client.InvokeLogout();
                    client.SetUserData(null);
                    result = new LogoutResult()
                    {
                        Success = true,
                    };
                }
            }
            catch (InvalidException e)
            {
                result = new LogoutResult
                {
                    Success = false,
                    Message = e.Message
                };
            }
            finally
            {
                client.MemSend(MessageTag.LogoutRequest, result);
            }
        }
        else if (tag == MessageTag.PlayRequest)
        {
            PlayResult result = null!;
            try
            {
                lock (client.StateLock)
                {
                    if (!client.IsLoggedIn())
                    {
                        throw new InvalidException(Strings.NotLoggedIn);
                    }
                    var user = client.UserData!;
                    result = new PlayResult()
                    {
                        Success = true,
                        User = new UserInfo(user),
                    };
                    client.ChangeState(new LobbyState(client));
                    client.OnEnterGame();
                }
            }
            catch (InvalidException e)
            {
                result = new PlayResult
                {
                    Success = false,
                    Message = e.Message
                };
            }
            finally
            {
                client.MemSend(MessageTag.PlayRequest, result);
            }
        }
    }

    public void OnLeave()
    {
    }

    public void OnDisconnect(IProtocol<MessageTag> protocol)
    {
    }
}
