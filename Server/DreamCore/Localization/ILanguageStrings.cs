namespace DreamCore.Localization;

/// <summary>
/// Mọi câu chữ server gửi về client. Thêm câu mới: thêm abstract ở đây, rồi điền ở VietnameseStrings + EnglishStrings, rồi thêm vào Strings.
/// </summary>
public abstract class ILanguageStrings
{
    public abstract string ConnectSuccess { get; }
    public abstract string VersionValid { get; }
    public abstract string VersionInvalid { get; }
    public abstract string ReconnectClientNotFound { get; }
    public abstract string LoginSuccess { get; }
    public abstract string RegisterSuccess { get; }
    public abstract string NotLoggedIn { get; }
    public abstract string AlreadyLoggedIn { get; }
    public abstract string OtherDeviceLogin { get; }
    public abstract string UsernameRequired { get; }
    public abstract string UsernameTooShort { get; }
    public abstract string UsernameTooLong { get; }
    public abstract string UsernameContainsWhitespace { get; }
    public abstract string PasswordRequired { get; }
    public abstract string PasswordTooShort { get; }
    public abstract string PasswordTooLong { get; }
    public abstract string UsernameAlreadyExists { get; }
    public abstract string UsernameOrPasswordInvalid { get; }
    public abstract string ChatEmpty { get; }
    public abstract string ChatTooLong { get; }
}
