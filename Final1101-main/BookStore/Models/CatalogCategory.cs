using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BookStore.Models;

/// <summary>
/// Представляет категорию товара.
/// </summary>
[Table("Categories")]
public class CatalogCategory
{
    [Key]
    public int Id { get; set; }

    [Column("Name")]
    public string Name { get; set; } = "";
}
