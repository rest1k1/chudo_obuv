using System.ComponentModel.DataAnnotations;

namespace BookStore.Api.Models;

/// <summary>
/// Содержит изменяемые дату доставки и статус заказа.
/// </summary>
public class OrderUpdateRequest
{
    [Required]
    public string DeliveryDate { get; set; } = "";

    [Required]
    public string Status { get; set; } = "";
}
