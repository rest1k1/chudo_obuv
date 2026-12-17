using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BookStore.Models;

/// <summary>
/// Представляет роль пользователя.
/// </summary>
[Table("Roles")]
public class UserRole
{
    [Key]
    public int Id { get; set; }

    [Column("Name")]
    public string Name { get; set; } = "";
}
