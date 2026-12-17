using BookStore.Models;
using System.ComponentModel.DataAnnotations.Schema;

/// <summary>
/// Товар заказа.
/// </summary>
public class OrderItem
{
    public int Id { get; set; }

    public int OrderId { get; set; }

    public Order? Order { get; set; }

    public int ProductId { get; set; }

    public Product? Product { get; set; }

    public int Quantity { get; set; }

    [Column("Price")]
    public double UnitPrice { get; set; }

}
