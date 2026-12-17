using BookStore.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace BookStore.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(
        DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Product> Products
    {
        get;
        set;
    } = null!;

    public DbSet<Order> Orders
    {
        get;
        set;
    } = null!;

    public DbSet<Manufacturer> Manufacturers { get; set; } = null!;

    public DbSet<Category> Categories { get; set; } = null!;

    public DbSet<OrderStatus> OrderStatuses { get; set; } = null!;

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

        modelBuilder.Entity<Order>()
            .HasOne(order => order.StatusInfo)
            .WithMany()
            .HasForeignKey(order => order.StatusId);
    }
}
