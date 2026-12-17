using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BookStore.Web.Models;

/// <summary>
/// Представляет информацию о товаре (книге).
/// </summary>
[Table("Products")]
public class Product
{
    [Key]
    public int Id { get; set; }

    [Column("Артикул")]
    public string Article { get; set; } = "";

    [Column("Наименование товара")]
    public string Name { get; set; } = "";

    [Column("Единица измерения")]
    public string Unit { get; set; } = "";

    [Column("Цена")]
    public double Price { get; set; }

    [Column("Автор")]
    public string Author { get; set; } = "";

    public int ManufacturerId { get; set; }

    public Manufacturer ManufacturerInfo { get; set; } = null!;

    public int CategoryId { get; set; }

    public Category CategoryInfo { get; set; } = null!;

    [Column("Действующая скидка")]
    public int Discount { get; set; }

    [Column("Кол-во на складе")]
    public int StockCount { get; set; }

    [Column("Описание товара")]
    public string? Description { get; set; }

    [Column("Фото")]
    public string? Photo { get; set; }

    /// <summary>
    /// Возвращает цену товара с учётом скидки.
    /// </summary>
    [NotMapped]
    public decimal DiscountedPrice =>
        Math.Round(
            (decimal)Price * (100 - Discount) / 100,
            2,
            MidpointRounding.AwayFromZero);

    [NotMapped]
    public string Manufacturer => ManufacturerInfo?.Name ?? "";

    [NotMapped]
    public string Category => CategoryInfo?.Name ?? "";
}

/// <summary>
/// Представляет производителя товара.
/// </summary>
[Table("Manufacturers")]
public class Manufacturer
{
    [Key]
    public int Id { get; set; }

    public string Name { get; set; } = "";
}

/// <summary>
/// Представляет категорию товара.
/// </summary>
[Table("Categories")]
public class Category
{
    [Key]
    public int Id { get; set; }

    public string Name { get; set; } = "";
}