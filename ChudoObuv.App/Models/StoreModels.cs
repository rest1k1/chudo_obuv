using System.Collections.ObjectModel;
using System.IO;

namespace ChudoObuv;

public static class AppState
{
    public static StoreUser? CurrentUser { get; set; }
    public static ObservableCollection<CartLine> Cart { get; } = [];
}

public sealed record StoreUser(
    int UserId,
    string Login,
    string Surname,
    string Name,
    string Patronymic,
    string Role)
{
    public string FullName => $"{Surname} {Name} {Patronymic}".Trim();
}

public sealed record Product(
    int ProductId,
    string Category,
    string Subcategory,
    string Manufacturer,
    string Title,
    string Picture,
    string Material,
    string Description,
    decimal Price,
    decimal DisplayPrice,
    int AvailableAmount)
{
    public string ImagePath
    {
        get
        {
            string path = Path.Combine(AppContext.BaseDirectory, "Assets", "Images", Picture);
            return !string.IsNullOrWhiteSpace(Picture) && File.Exists(path)
                ? path
                : Path.Combine(AppContext.BaseDirectory, "Assets", "picture.png");
        }
    }

    public string AvailabilityText => AvailableAmount > 5 ? "много" : "мало";
}

public sealed record StockSize(double Size, int AvailableAmount)
{
    public string DisplayName => $"{Size:0.##} (доступно: {AvailableAmount})";
}

public sealed record CartLine(Product Product, double Size, int Amount)
{
    public decimal UnitPrice => Product.DisplayPrice;
    public decimal Total => UnitPrice * Amount;
}

public sealed record OrderSummary(
    int OrderId,
    DateTime OrderDate,
    string CustomerName,
    string CustomerLogin,
    int ItemCount,
    decimal Total);

public sealed record OrderLine(
    int OrderId,
    int ProductId,
    double Size,
    string ProductTitle,
    string Manufacturer,
    int Amount,
    decimal UnitPrice)
{
    public decimal Total => UnitPrice * Amount;
}
