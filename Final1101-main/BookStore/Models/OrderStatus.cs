using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BookStore.Models;

/// <summary>
/// Представляет статус заказа.
/// </summary>
[Table("OrderStatuses")]
public class OrderStatus
{
    [Key]
    public int Id { get; set; }

    [Column("Name")]
    public string Name { get; set; } = "";
}
