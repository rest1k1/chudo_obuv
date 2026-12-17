using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BookStore.Models;

/// <summary>
/// Представляет производителя товара.
/// </summary>
[Table("Manufacturers")]
public class CatalogManufacturer
{
    [Key]
    public int Id { get; set; }

    [Column("Name")]
    public string Name { get; set; } = "";
}
