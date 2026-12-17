using BookStore.Api.Data;
using BookStore.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookStoreApi.Controllers;

/// <summary>
/// Контроллер для управления товарами.
/// Предоставляет методы для получения, создания,
/// изменения и удаления товаров.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly AppDbContext _databaseContext;

    /// <summary>
    /// Инициализирует новый экземпляр контроллера товаров.
    /// </summary>
    public ProductsController(AppDbContext databaseContext)
    {
        _databaseContext = databaseContext;
    }

    /// <summary>
    /// Получает список всех товаров.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Get()
    {
        List<Product> products =
            await _databaseContext.Products
                .Include(product => product.ManufacturerInfo)
                .Include(product => product.CategoryInfo)
                .ToListAsync();

        return Ok(products);
    }

    /// <summary>
    /// Получает товар по его идентификатору.
    /// </summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        Product? product =
            await _databaseContext.Products
                .Include(item => item.ManufacturerInfo)
                .Include(item => item.CategoryInfo)
                .FirstOrDefaultAsync(item => item.Id == id);

        if (product == null)
        {
            return NotFound();
        }

        return Ok(product);
    }

    /// <summary>
    /// Создаёт новый товар.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Create(Product product)
    {
        _databaseContext.Products.Add(product);

        await _databaseContext.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetById),
            new { id = product.Id },
            product);
    }

    /// <summary>
    /// Обновляет информацию о существующем товаре.
    /// </summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(
        int id,
        Product product)
    {
        if (id != product.Id)
        {
            return BadRequest();
        }

        _databaseContext.Products.Update(product);

        await _databaseContext.SaveChangesAsync();

        return Ok(product);
    }

    /// <summary>
    /// Удаляет товар по его идентификатору.
    /// </summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        Product? product =
            await _databaseContext.Products.FindAsync(id);

        if (product == null)
        {
            return NotFound();
        }

        _databaseContext.Products.Remove(product);

        await _databaseContext.SaveChangesAsync();

        return Ok();
    }
}