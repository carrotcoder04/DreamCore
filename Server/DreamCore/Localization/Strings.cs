namespace DreamCore.Localization;

public static class Strings
{
    private static ILanguageStrings _current = new VietnameseStrings();

    public static Language CurrentLanguage
    {
        get => _current is VietnameseStrings ? Language.Vietnamese : Language.English;
        set => _current = value == Language.Vietnamese ? new VietnameseStrings() : new EnglishStrings();
    }

    public static string ConnectSuccess => _current.ConnectSuccess;
    public static string VersionValid => _current.VersionValid;
    public static string VersionInvalid => _current.VersionInvalid;
    public static string ReconnectClientNotFound => _current.ReconnectClientNotFound;
    public static string LoginSuccess => _current.LoginSuccess;
    public static string RegisterSuccess => _current.RegisterSuccess;
    public static string NotLoggedIn => _current.NotLoggedIn;
    public static string AlreadyLoggedIn => _current.AlreadyLoggedIn;
    public static string OtherDeviceLogin => _current.OtherDeviceLogin;
    public static string UsernameRequired => _current.UsernameRequired;
    public static string UsernameTooShort => _current.UsernameTooShort;
    public static string UsernameTooLong => _current.UsernameTooLong;
    public static string UsernameContainsWhitespace => _current.UsernameContainsWhitespace;
    public static string PasswordRequired => _current.PasswordRequired;
    public static string PasswordTooShort => _current.PasswordTooShort;
    public static string PasswordTooLong => _current.PasswordTooLong;
    public static string UsernameAlreadyExists => _current.UsernameAlreadyExists;
    public static string UsernameOrPasswordInvalid => _current.UsernameOrPasswordInvalid;
    public static string ChatEmpty => _current.ChatEmpty;
    public static string ChatTooLong => _current.ChatTooLong;
}
