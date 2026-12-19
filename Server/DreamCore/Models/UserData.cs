using System.ComponentModel.DataAnnotations;

namespace DreamCore.Models;

/// <summary>
/// Tài khoản game (bảng Users). Thêm cột mới ở đây rồi chạy `dotnet ef migrations add TenMigration`.
/// </summary>
public class UserData
{
    [Key]
    public int Id { get; set; }
    [MaxLength(32)]
    public string DisplayName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime LastLogin { get; set; }
}
