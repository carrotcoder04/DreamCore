using DreamCore.Exceptions;
using DreamCore.Localization;
using DreamCore.Models;
using DreamCore.Utils;
using MemoryPack;
using Microsoft.EntityFrameworkCore;

namespace DreamCore.Network.Models;

[MemoryPackable]
public partial class RegisterRequest
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;

    public async Task<RegisterResult> Register()
    {
        if (!LoginWithUsernamePassword.TryValidate(Username, Password, out var message))
        {
            throw new InvalidException(message);
        }
        await using var db = await Program.CreateDbAsync();
        if (await db.LocalAccounts.AnyAsync(x => x.Username == Username))
        {
            throw new InvalidException(Strings.UsernameAlreadyExists);
        }
        var now = DateTime.UtcNow;
        var user = new UserData()
        {
            DisplayName = Username,
            CreatedAt = now,
            LastLogin = now,
        };
        db.LocalAccounts.Add(new LocalAccount()
        {
            Username = Username,
            PasswordHash = PasswordService.Hash(Password),
            CreatedAt = now,
            UserData = user,
        });
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Hai người đăng ký cùng tên một lúc: unique index chặn người sau.
            throw new InvalidException(Strings.UsernameAlreadyExists);
        }
        return new RegisterResult()
        {
            Success = true,
            Message = Strings.RegisterSuccess,
        };
    }
}
