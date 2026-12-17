using BookStore.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace BookStore.Web.Data;

/// <summary>
/// Контекст базы данных веб-приложения BookStore.
/// </summary>
public class AppDbContext : DbContext
{
    /// <summary>
    /// Инициализирует новый экземпляр контекста базы данных.
    /// </summary>
    public AppDbContext(
        DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    /// <summary>
    /// Таблица товаров.
    /// </summary>
    public DbSet<Product> Products
    {
        get;
        set;
    } = null!;

    public DbSet<Manufacturer> Manufacturers { get; set; } = null!;

    public DbSet<Category> Categories { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Product>()
            .HasOne(product => product.ManufacturerInfo)
            .WithMany()
            .HasForeignKey(product => product.ManufacturerId);

        modelBuilder.Entity<Product>()
            .HasOne(product => product.CategoryInfo)
            .WithMany()
            .HasForeignKey(product => product.CategoryId);
    }
}