using DreamCore.Exceptions;
using DreamCore.Localization;
using DreamCore.Models;
using DreamCore.Utils;
using MemoryPack;
using Microsoft.EntityFrameworkCore;

namespace DreamCore.Network.Models;

[MemoryPackable]
public partial class LoginWithUsernamePassword : ILogin
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;

    public SignInProvider GetSignInProvider()
    {
        return SignInProvider.UsernamePassword;
    }

    public static bool TryValidate(string username, string password, out string message)
    {
        if (string.IsNullOrWhiteSpace(username))
        {
            message = Strings.UsernameRequired;
            return false;
        }
        if (username.Length < 4)
        {
            message = Strings.UsernameTooShort;
            return false;
        }
        if (username.Length > 32)
        {
            message = Strings.UsernameTooLong;
            return false;
        }
        if (username.Any(char.IsWhiteSpace))
        {
            message = Strings.UsernameContainsWhitespace;
            return false;
        }
        if (string.IsNullOrEmpty(password))
        {
            message = Strings.PasswordRequired;
            return false;
        }
        if (password.Length < 6)
        {
            message = Strings.PasswordTooShort;
            return false;
        }
        if (password.Length > 64)
        {
            message = Strings.PasswordTooLong;
            return false;
        }
        message = string.Empty;
        return true;
    }

    public async Task<(LoginResult Result, UserData User)> Login(Client client)
    {
        if (!TryValidate(Username, Password, out var message))
        {
            throw new InvalidException(message);
        }
        await using var db = await Program.CreateDbAsync();
        var account = await db.LocalAccounts
            .AsNoTracking()
            .Include(x => x.UserData)
            .FirstOrDefaultAsync(x => x.Username == Username);
        if (account == null || !PasswordService.Verify(Password, account.PasswordHash))
        {
            throw new InvalidException(Strings.UsernameOrPasswordInvalid);
        }
        var user = account.UserData;
        var result = new LoginResult()
        {
            Success = true,
            Message = Strings.LoginSuccess,
            User = new UserInfo(user),
            AccountAlias = Username,
        };
        return (result, user);
    }
}
