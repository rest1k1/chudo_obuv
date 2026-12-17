using BookStore.Data;
using BookStore.Models;
using Microsoft.EntityFrameworkCore;
namespace BookStore.Services;

/// <summary>
/// Сервис для работы с товарами.
/// </summary>
public class ProductService
{
    /// <summary>
    /// Получение списка товаров.
    /// </summary>
    /// <returns>Список товаров.</returns>
    public List<Product> GetProducts()
    {
        using AppDbContext databaseContext = new();

        return databaseContext.Products
            .Include(product => product.ManufacturerInfo)
            .Include(product => product.CategoryInfo)
            .ToList();
    }
}
