using BookStore.Api.Data;
using BookStore.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace BookStoreApi.Controllers;

/// <summary>
/// Предоставляет методы для получения и обновления заказов покупателей.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class OrdersController : ControllerBase
{
    private readonly AppDbContext _databaseContext;

    /// <summary>
    /// Создаёт контроллер заказов с настроенным контекстом базы данных.
    /// </summary>
    public OrdersController(AppDbContext databaseContext)
    {
        _databaseContext = databaseContext;
    }

    /// <summary>
    /// Получает список всех заказов.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<List<Order>>> GetAll()
    {
        return await _databaseContext.Orders
            .AsNoTracking()
            .Include(order => order.StatusInfo)
            .Include(order => order.OrderItems)
                .ThenInclude(item => item.Product)
            .OrderBy(order => order.OrderNumber)
            .ToListAsync();
    }

    /// <summary>
    /// Получает заказ по его номеру.
    /// </summary>
    [HttpGet("{orderNumber:int}")]
    public async Task<ActionResult<Order>> GetByNumber(int orderNumber)
    {
        Order? order = await _databaseContext.Orders
            .AsNoTracking()
            .Include(item => item.StatusInfo)
            .Include(item => item.OrderItems)
                .ThenInclude(item => item.Product)
            .FirstOrDefaultAsync(
                item => item.OrderNumber == orderNumber);

        return order is null ? NotFound() : Ok(order);
    }

    /// <summary>
    /// Обновляет дату доставки и статус заказа.
    /// </summary>
    [HttpPut("{orderNumber:int}")]
    public async Task<IActionResult> Update(
        int orderNumber,
        OrderUpdateRequest request)
    {
        string[] allowedStatuses =
        [
            "Новый",
            "В обработке",
            "Завершен"
        ];

        if (!allowedStatuses.Contains(request.Status))
        {
            return BadRequest(
                "Статус должен быть: Новый, В обработке или Завершен.");
        }

        if (!DateTime.TryParseExact(
            request.DeliveryDate,
            ["dd.MM.yyyy", "yyyy-MM-dd"],
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out DateTime deliveryDate))
        {
            return BadRequest(
                "Дата доставки должна быть корректной датой.");
        }

        Order? order = await _databaseContext.Orders
            .FirstOrDefaultAsync(
                item => item.OrderNumber == orderNumber);

        if (order is null)
        {
            return NotFound();
        }

        OrderStatus? status = await _databaseContext.OrderStatuses
            .SingleOrDefaultAsync(item => item.Name == request.Status);

        if (status is null)
        {
            return BadRequest(
                "Указанный статус отсутствует в базе данных.");
        }

        order.DeliveryDate = deliveryDate.ToString(
            "dd.MM.yyyy",
            CultureInfo.InvariantCulture);
        order.StatusId = status.Id;

        await _databaseContext.SaveChangesAsync();

        return NoContent();
    }
}
