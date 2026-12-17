using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;

namespace BookStore.Api.Models;

/// <summary>
/// Представляет заказ покупателя, сохранённый в базе данных.
/// </summary>
[Table("Orders")]
public class Order
{
    [Key]
    public int Id { get; set; }

    [Column("Номер заказа")]
    public int OrderNumber { get; set; }

    [Column("Дата заказа")]
    public string? OrderDate { get; set; }

    [Column("Дата доставки")]
    public string? DeliveryDate { get; set; }

    public int StatusId { get; set; }

    public OrderStatus? StatusInfo { get; set; }

    public int? ClientId { get; set; }

    [Column("Код для получения")]
    public int? CodeForReceive { get; set; }

    public List<OrderItem> OrderItems { get; set; } = new();

    [NotMapped]
    public string Status => StatusInfo?.Name ?? "";

    [NotMapped]
    public string Article =>
        string.Join(
            ", ",
            OrderItems.Select(item =>
                $"{item.Product?.Article}, {item.Quantity}"));
}
