using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
namespace BookStore.Models;

/// <summary>
/// Модель товара.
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

    public CatalogManufacturer? ManufacturerInfo { get; set; }

    public int CategoryId { get; set; }

    public CatalogCategory? CategoryInfo { get; set; }

    [Column("Действующая скидка")]
    public int Discount { get; set; }

    [Column("Кол-во на складе")]
    public int StockCount { get; set; }

    [Column("Описание товара")]
    public string? Description { get; set; }

    [Column("Фото")]
    public string? Photo { get; set; }

    [NotMapped]
    public string Manufacturer =>
        ManufacturerInfo?.Name ?? "";

    [NotMapped]
    public string Category =>
        CategoryInfo?.Name ?? "";

    /// <summary>
    /// Возвращает путь к фотографии товара или изображению-заполнителю.
    /// </summary>
    [NotMapped]
    public string ImagePath
    {
        get
        {
            string imagePath = Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                "Images",
                "Products",
                Photo ?? "");

            return !string.IsNullOrWhiteSpace(Photo) &&
                File.Exists(imagePath)
                    ? imagePath
                    : Path.Combine(
                        AppDomain.CurrentDomain.BaseDirectory,
                        "Images",
                        "picture.png");
        }
    }

    /// <summary>
    /// Возвращает цену товара с учётом скидки.
    /// </summary>
    [NotMapped]
    public double DiscountedPrice =>
        Math.Round(Price * (100 - Discount) / 100, 2);

    /// <summary>
    /// Показывает, действует ли на товар скидка.
    /// </summary>
    [NotMapped]
    public bool HasDiscount => Discount > 0;
}