using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BookStore.Models;

/// <summary>
/// Модель пользователя.
/// </summary>
[Table("Users")]
public class User
{
    [Key]
    public int Id { get; set; }

    public int RoleId { get; set; }

    public UserRole? RoleInfo { get; set; }

    [Column("FullName")]
    public string FullName { get; set; } = "";

    [Column("Логин")]
    public string Login { get; set; } = "";

    [Column("Пароль")]
    public string Password { get; set; } = "";

    [NotMapped]
    public string Role =>
        RoleInfo?.Name ?? "";
}