namespace DreamCore.Localization;

public class VietnameseStrings : ILanguageStrings
{
    public override string ConnectSuccess => "Kết nối thành công";
    public override string VersionValid => "Phiên bản hợp lệ";
    public override string VersionInvalid => "Phiên bản không hợp lệ, hãy tải phiên bản mới!";
    public override string ReconnectClientNotFound => "Phiên kết nối cũ đã hết hạn, hãy đăng nhập lại";
    public override string LoginSuccess => "Đăng nhập thành công";
    public override string RegisterSuccess => "Đăng ký thành công";
    public override string NotLoggedIn => "Bạn chưa đăng nhập";
    public override string AlreadyLoggedIn => "Bạn đã đăng nhập rồi";
    public override string OtherDeviceLogin => "Tài khoản đã đăng nhập ở thiết bị khác";
    public override string UsernameRequired => "Vui lòng nhập tên tài khoản";
    public override string UsernameTooShort => "Tên tài khoản phải có ít nhất 4 ký tự";
    public override string UsernameTooLong => "Tên tài khoản tối đa 32 ký tự";
    public override string UsernameContainsWhitespace => "Tên tài khoản không được chứa khoảng trắng";
    public override string PasswordRequired => "Vui lòng nhập mật khẩu";
    public override string PasswordTooShort => "Mật khẩu phải có ít nhất 6 ký tự";
    public override string PasswordTooLong => "Mật khẩu tối đa 64 ký tự";
    public override string UsernameAlreadyExists => "Tên tài khoản đã tồn tại";
    public override string UsernameOrPasswordInvalid => "Sai tên tài khoản hoặc mật khẩu";
    public override string ChatEmpty => "Tin nhắn trống";
    public override string ChatTooLong => "Tin nhắn tối đa 200 ký tự";
}
