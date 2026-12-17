using BookStore.Models;
using Microsoft.EntityFrameworkCore;
namespace BookStore.Data
{

    /// <summary>
    /// Контекст базы данных приложения.
    /// </summary>
    public class AppDbContext : DbContext
    {
        public DbSet<Product> Products { get; set; } = null!;

        public DbSet<User> Users { get; set; } = null!;

        public DbSet<Order> Orders { get; set; } = null!;

        public DbSet<OrderItem> OrderItems { get; set; } = null!;

        public DbSet<CatalogManufacturer> Manufacturers { get; set; } = null!;

        public DbSet<CatalogCategory> Categories { get; set; } = null!;

        public DbSet<UserRole> Roles { get; set; } = null!;

        public DbSet<OrderStatus> OrderStatuses { get; set; } = null!;

        protected override void OnModelCreating(
            ModelBuilder modelBuilder)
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

            modelBuilder.Entity<User>()
                .HasOne(user => user.RoleInfo)
                .WithMany()
                .HasForeignKey(user => user.RoleId);

            modelBuilder.Entity<Order>()
                .HasOne(order => order.StatusInfo)
                .WithMany()
                .HasForeignKey(order => order.StatusId);

            modelBuilder.Entity<Order>()
                .HasOne(order => order.Client)
                .WithMany()
                .HasForeignKey(order => order.ClientId);
        }

        protected override void OnConfiguring(
            DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.UseSqlServer(
                @"Server=(localdb)\MSSQLLocalDB;Database=Final1101;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true",
                options => options.EnableRetryOnFailure());
        }

    }
}
