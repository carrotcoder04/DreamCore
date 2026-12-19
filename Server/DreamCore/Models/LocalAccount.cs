using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DreamCore.Models;

/// <summary>
/// Đăng nhập bằng username/password. Các kiểu đăng nhập khác (Google, Guest...) làm bảng riêng giống thế này.
/// </summary>
public class LocalAccount
{
    [Key]
    public int Id { get; set; }
    public int UserId { get; set; }
    [MaxLength(32)]
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    [ForeignKey(nameof(UserId))]
    public UserData UserData { get; set; } = null!;
}
