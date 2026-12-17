using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using BookStore.Models;

/// <summary>
/// Модель заказа.
/// </summary>
public class Order
{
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

    public User? Client { get; set; }

    [Column("Код для получения")]
    public int? CodeForReceive { get; set; }

    public List<OrderItem> OrderItems { get; set; } = new();

    [NotMapped]
    public string Status
    {
        get => PendingStatus ?? StatusInfo?.Name ?? "";
        set => PendingStatus = value;
    }

    [NotMapped]
    public string? PendingStatus { get; set; }

    [NotMapped]
    public string? ClientName => Client?.FullName;

    [NotMapped]
    public string Article =>
        string.Join(
            ", ",
            OrderItems.Select(item =>
                $"{item.Product?.Article}, {item.Quantity}"));
}