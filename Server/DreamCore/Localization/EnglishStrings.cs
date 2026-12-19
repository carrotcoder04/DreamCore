namespace DreamCore.Localization;

public class EnglishStrings : ILanguageStrings
{
    public override string ConnectSuccess => "Connected";
    public override string VersionValid => "Version accepted";
    public override string VersionInvalid => "Unsupported version, please update the game!";
    public override string ReconnectClientNotFound => "Session expired, please log in again";
    public override string LoginSuccess => "Logged in";
    public override string RegisterSuccess => "Account created";
    public override string NotLoggedIn => "You are not logged in";
    public override string AlreadyLoggedIn => "You are already logged in";
    public override string OtherDeviceLogin => "Your account was logged in on another device";
    public override string UsernameRequired => "Username is required";
    public override string UsernameTooShort => "Username must be at least 4 characters";
    public override string UsernameTooLong => "Username must be at most 32 characters";
    public override string UsernameContainsWhitespace => "Username must not contain spaces";
    public override string PasswordRequired => "Password is required";
    public override string PasswordTooShort => "Password must be at least 6 characters";
    public override string PasswordTooLong => "Password must be at most 64 characters";
    public override string UsernameAlreadyExists => "Username already exists";
    public override string UsernameOrPasswordInvalid => "Wrong username or password";
    public override string ChatEmpty => "Message is empty";
    public override string ChatTooLong => "Message must be at most 200 characters";
}
