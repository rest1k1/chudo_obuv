using Microsoft.Data.Sqlite;
using System.Globalization;
using System.IO;

namespace ChudoObuv;

public static class StoreRepository
{
    private const string DiscountedPriceExpression = """
        CASE WHEN NOT EXISTS (
            SELECT 1
            FROM OrderItem AS previousItem
            JOIN "Order" AS previousOrder ON previousOrder.OrderId = previousItem.OrderId
            WHERE previousItem.ProductId = p.ProductId
              AND date(previousOrder.OrderDate) >= $previousMonthStart
              AND date(previousOrder.OrderDate) < $currentMonthStart
        ) THEN ROUND(p.Price * 0.75, 2) ELSE p.Price END
        """;

    private static readonly string DatabaseDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Чудо Обувь");

    private static readonly string DatabasePath = Path.Combine(DatabaseDirectory, "shoe_store.db");

    private static string ConnectionString => new SqliteConnectionStringBuilder
    {
        DataSource = DatabasePath,
        ForeignKeys = true
    }.ToString();

    public static void Initialize()
    {
        Directory.CreateDirectory(DatabaseDirectory);
        using SqliteConnection connection = OpenConnection();
        using SqliteCommand check = connection.CreateCommand();
        check.CommandText = "SELECT 1 FROM sqlite_master WHERE type = 'table' AND name = 'Product';";
        if (check.ExecuteScalar() is not null)
        {
            EnsureOrderItemRelationships(connection);
            return;
        }

        string scriptPath = Path.Combine(AppContext.BaseDirectory, "database.sql");
        if (!File.Exists(scriptPath))
        {
            throw new FileNotFoundException("Рядом с приложением отсутствует database.sql.", scriptPath);
        }

        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = File.ReadAllText(scriptPath);
        command.ExecuteNonQuery();
        EnsureOrderItemRelationships(connection);
    }

    private static void EnsureOrderItemRelationships(SqliteConnection connection)
    {
        HashSet<(string Table, string From, string To)> expected =
        [
            ("Order", "OrderId", "OrderId"),
            ("Product", "ProductId", "ProductId"),
            ("Size", "Size", "Size")
        ];
        HashSet<(string Table, string From, string To)> actual = [];

        using (SqliteCommand command = connection.CreateCommand())
        {
            command.CommandText = "PRAGMA foreign_key_list('OrderItem');";
            using SqliteDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                actual.Add((reader.GetString(2), reader.GetString(3), reader.GetString(4)));
            }
        }

        if (actual.SetEquals(expected))
        {
            return;
        }

        using (SqliteCommand command = connection.CreateCommand())
        {
            command.CommandText = "PRAGMA foreign_keys = OFF;";
            command.ExecuteNonQuery();
        }

        try
        {
            using SqliteTransaction transaction = connection.BeginTransaction();
            using SqliteCommand command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = """
                CREATE TABLE OrderItem_rebuilt (
                    OrderId INTEGER NOT NULL,
                    ProductId INTEGER NOT NULL,
                    Size REAL NOT NULL,
                    Amount INTEGER NOT NULL CHECK (Amount > 0),
                    PRIMARY KEY (OrderId, ProductId, Size),
                    FOREIGN KEY (OrderId) REFERENCES "Order"(OrderId)
                        ON UPDATE CASCADE ON DELETE CASCADE,
                    FOREIGN KEY (ProductId) REFERENCES Product(ProductId)
                        ON UPDATE CASCADE ON DELETE RESTRICT,
                    FOREIGN KEY (Size) REFERENCES Size(Size)
                        ON UPDATE CASCADE ON DELETE RESTRICT
                );
                INSERT INTO OrderItem_rebuilt (OrderId, ProductId, Size, Amount)
                    SELECT OrderId, ProductId, Size, Amount FROM OrderItem;
                DROP TABLE OrderItem;
                ALTER TABLE OrderItem_rebuilt RENAME TO OrderItem;
                """;
            command.ExecuteNonQuery();
            transaction.Commit();
        }
        finally
        {
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = "PRAGMA foreign_keys = ON;";
            command.ExecuteNonQuery();
        }

        using SqliteCommand check = connection.CreateCommand();
        check.CommandText = "PRAGMA foreign_key_check;";
        using SqliteDataReader violations = check.ExecuteReader();
        if (violations.Read())
        {
            throw new InvalidOperationException(
                "После обновления связей таблицы OrderItem обнаружено нарушение ссылочной целостности.");
        }
    }

    public static StoreUser? FindUser(string login)
    {
        using SqliteConnection connection = OpenConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = """
            SELECT u.UserId, u.Login, u.Surname, u.Name, u.Patronymic, r.Name
            FROM User AS u
            JOIN Role AS r ON r.RoleId = u.RoleId
            WHERE u.Login = $login COLLATE NOCASE;
            """;
        command.Parameters.AddWithValue("$login", login.Trim());
        using SqliteDataReader reader = command.ExecuteReader();
        return reader.Read()
            ? new StoreUser(reader.GetInt32(0), reader.GetString(1), reader.GetString(2),
                reader.GetString(3), reader.GetString(4), reader.GetString(5))
            : null;
    }

    public static List<Product> GetProducts(
        string search,
        string category,
        string sort)
    {
        AddDiscountPeriod(out string previousMonthStart, out string currentMonthStart);
        using SqliteConnection connection = OpenConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = $$"""
            SELECT p.ProductId, p.Category, p.Subcategory, p.Manufacturer, p.Title,
                   p.Picture, p.Material, p.Description, p.Price,
                   {{DiscountedPriceExpression}} AS DisplayPrice,
                   COALESCE(SUM(si.AvailableAmount), 0) AS AvailableAmount
            FROM Product AS p
            LEFT JOIN StockItem AS si ON si.ProductId = p.ProductId
            WHERE ($category = '' OR p.Category = $category)
            GROUP BY p.ProductId
            ORDER BY
              CASE WHEN $sort = 'price_asc' THEN DisplayPrice END ASC,
              CASE WHEN $sort = 'price_desc' THEN DisplayPrice END DESC,
              p.ProductId;
            """;
        command.Parameters.AddWithValue("$category", category);
        command.Parameters.AddWithValue("$sort", sort);
        command.Parameters.AddWithValue("$previousMonthStart", previousMonthStart);
        command.Parameters.AddWithValue("$currentMonthStart", currentMonthStart);

        List<Product> products = [];
        using SqliteDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            products.Add(ReadProduct(reader));
        }

        string searchText = search.Trim();
        return searchText.Length == 0
            ? products
            : products.Where(product =>
                product.Title.Contains(searchText, StringComparison.CurrentCultureIgnoreCase)
                || product.Description.Contains(searchText, StringComparison.CurrentCultureIgnoreCase))
                .ToList();
    }

    public static List<string> GetCategories()
    {
        using SqliteConnection connection = OpenConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT DISTINCT Category FROM Product ORDER BY Category;";
        using SqliteDataReader reader = command.ExecuteReader();
        List<string> values = [];
        while (reader.Read())
        {
            values.Add(reader.GetString(0));
        }

        return values;
    }

    public static Product? GetProduct(int productId)
    {
        AddDiscountPeriod(out string previousMonthStart, out string currentMonthStart);
        using SqliteConnection connection = OpenConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = $$"""
            SELECT p.ProductId, p.Category, p.Subcategory, p.Manufacturer, p.Title,
                   p.Picture, p.Material, p.Description, p.Price,
                   {{DiscountedPriceExpression}} AS DisplayPrice,
                   COALESCE(SUM(si.AvailableAmount), 0) AS AvailableAmount
            FROM Product AS p
            LEFT JOIN StockItem AS si ON si.ProductId = p.ProductId
            WHERE p.ProductId = $productId
            GROUP BY p.ProductId;
            """;
        command.Parameters.AddWithValue("$productId", productId);
        command.Parameters.AddWithValue("$previousMonthStart", previousMonthStart);
        command.Parameters.AddWithValue("$currentMonthStart", currentMonthStart);
        using SqliteDataReader reader = command.ExecuteReader();
        return reader.Read() ? ReadProduct(reader) : null;
    }

    public static List<StockSize> GetSizes(int productId)
    {
        using SqliteConnection connection = OpenConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = """
            SELECT Size, AvailableAmount
            FROM StockItem
            WHERE ProductId = $productId
            ORDER BY Size;
            """;
        command.Parameters.AddWithValue("$productId", productId);
        using SqliteDataReader reader = command.ExecuteReader();
        List<StockSize> sizes = [];
        while (reader.Read())
        {
            sizes.Add(new StockSize(reader.GetDouble(0), reader.GetInt32(1)));
        }

        return sizes;
    }

    public static List<StoreUser> GetCustomers()
    {
        using SqliteConnection connection = OpenConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = """
            SELECT u.UserId, u.Login, u.Surname, u.Name, u.Patronymic, r.Name
            FROM User AS u
            JOIN Role AS r ON r.RoleId = u.RoleId
            WHERE r.Name = 'Авторизованный пользователь'
            ORDER BY u.Surname, u.Name;
            """;
        using SqliteDataReader reader = command.ExecuteReader();
        List<StoreUser> customers = [];
        while (reader.Read())
        {
            customers.Add(new StoreUser(reader.GetInt32(0), reader.GetString(1),
                reader.GetString(2), reader.GetString(3), reader.GetString(4), reader.GetString(5)));
        }

        return customers;
    }

    public static List<OrderSummary> GetOrders()
    {
        AddDiscountPeriod(out string previousMonthStart, out string currentMonthStart);
        using SqliteConnection connection = OpenConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = $$"""
            SELECT o.OrderId, o.OrderDate,
                   u.Surname || ' ' || u.Name || ' ' || u.Patronymic,
                   u.Login, COUNT(oi.OrderId),
                   COALESCE(SUM(oi.Amount * ({{DiscountedPriceExpression}})), 0)
            FROM "Order" AS o
            JOIN User AS u ON u.UserId = o.UserId
            LEFT JOIN OrderItem AS oi ON oi.OrderId = o.OrderId
            LEFT JOIN Product AS p ON p.ProductId = oi.ProductId
            GROUP BY o.OrderId
            ORDER BY o.OrderDate DESC, o.OrderId DESC;
            """;
        command.Parameters.AddWithValue("$previousMonthStart", previousMonthStart);
        command.Parameters.AddWithValue("$currentMonthStart", currentMonthStart);
        using SqliteDataReader reader = command.ExecuteReader();
        List<OrderSummary> orders = [];
        while (reader.Read())
        {
            orders.Add(new OrderSummary(
                reader.GetInt32(0),
                DateTime.Parse(reader.GetString(1), CultureInfo.InvariantCulture),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetInt32(4),
                reader.GetDecimal(5)));
        }

        return orders;
    }

    public static List<OrderLine> GetOrderLines(int orderId)
    {
        AddDiscountPeriod(out string previousMonthStart, out string currentMonthStart);
        using SqliteConnection connection = OpenConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = $$"""
            SELECT oi.OrderId, oi.ProductId, oi.Size, p.Title, p.Manufacturer,
                   oi.Amount, {{DiscountedPriceExpression}} AS UnitPrice
            FROM OrderItem AS oi
            JOIN Product AS p ON p.ProductId = oi.ProductId
            WHERE oi.OrderId = $orderId
            ORDER BY p.Title, oi.Size;
            """;
        command.Parameters.AddWithValue("$orderId", orderId);
        command.Parameters.AddWithValue("$previousMonthStart", previousMonthStart);
        command.Parameters.AddWithValue("$currentMonthStart", currentMonthStart);
        using SqliteDataReader reader = command.ExecuteReader();
        List<OrderLine> lines = [];
        while (reader.Read())
        {
            lines.Add(new OrderLine(reader.GetInt32(0), reader.GetInt32(1),
                reader.GetDouble(2), reader.GetString(3), reader.GetString(4),
                reader.GetInt32(5), reader.GetDecimal(6)));
        }

        return lines;
    }

    public static DateTime GetOrderDate(int orderId)
    {
        using SqliteConnection connection = OpenConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT OrderDate FROM \"Order\" WHERE OrderId = $orderId;";
        command.Parameters.AddWithValue("$orderId", orderId);
        object? result = command.ExecuteScalar();
        if (result is not string value)
        {
            throw new InvalidOperationException("Выбранный заказ не найден.");
        }

        return DateTime.Parse(value, CultureInfo.InvariantCulture);
    }

    public static void PlaceOrder(int userId, IReadOnlyCollection<CartLine> items)
    {
        if (items.Count == 0)
        {
            throw new InvalidOperationException("Добавьте товар в заказ перед подтверждением.");
        }

        using SqliteConnection connection = OpenConnection();
        using SqliteTransaction transaction = connection.BeginTransaction();
        using SqliteCommand orderCommand = connection.CreateCommand();
        orderCommand.Transaction = transaction;
        orderCommand.CommandText = """
            INSERT INTO "Order" (UserId, OrderDate)
            VALUES ($userId, $orderDate);
            SELECT last_insert_rowid();
            """;
        orderCommand.Parameters.AddWithValue("$userId", userId);
        orderCommand.Parameters.AddWithValue("$orderDate", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        long orderId = (long)orderCommand.ExecuteScalar()!;

        foreach (CartLine item in items)
        {
            AddOrderLine(connection, transaction, (int)orderId, item.Product.ProductId, item.Size, item.Amount);
        }

        transaction.Commit();
    }

    public static void CreateOrder(
        int userId,
        DateTime orderDate,
        int productId,
        double size,
        int amount)
    {
        if (amount <= 0)
        {
            throw new InvalidOperationException("Количество пар должно быть больше нуля.");
        }

        using SqliteConnection connection = OpenConnection();
        using SqliteTransaction transaction = connection.BeginTransaction();
        using SqliteCommand orderCommand = connection.CreateCommand();
        orderCommand.Transaction = transaction;
        orderCommand.CommandText = """
            INSERT INTO "Order" (UserId, OrderDate)
            VALUES ($userId, $orderDate);
            SELECT last_insert_rowid();
            """;
        orderCommand.Parameters.AddWithValue("$userId", userId);
        orderCommand.Parameters.AddWithValue("$orderDate", orderDate.ToString("yyyy-MM-dd HH:mm:ss"));
        long orderId = (long)orderCommand.ExecuteScalar()!;
        AddOrderLine(connection, transaction, (int)orderId, productId, size, amount);
        transaction.Commit();
    }

    public static void AddOrderItem(int orderId, int productId, double size, int amount)
    {
        if (amount <= 0)
        {
            throw new InvalidOperationException("Количество пар должно быть больше нуля.");
        }

        using SqliteConnection connection = OpenConnection();
        using SqliteTransaction transaction = connection.BeginTransaction();
        AddOrderLine(connection, transaction, orderId, productId, size, amount);
        transaction.Commit();
    }

    public static void RemoveOrderItem(OrderLine line)
    {
        using SqliteConnection connection = OpenConnection();
        using SqliteTransaction transaction = connection.BeginTransaction();
        using SqliteCommand delete = connection.CreateCommand();
        delete.Transaction = transaction;
        delete.CommandText = """
            DELETE FROM OrderItem
            WHERE OrderId = $orderId AND ProductId = $productId AND Size = $size;
            """;
        delete.Parameters.AddWithValue("$orderId", line.OrderId);
        delete.Parameters.AddWithValue("$productId", line.ProductId);
        delete.Parameters.AddWithValue("$size", line.Size);
        if (delete.ExecuteNonQuery() != 1)
        {
            throw new InvalidOperationException("Товарная позиция уже отсутствует в заказе.");
        }

        AdjustStock(connection, transaction, line.ProductId, line.Size, line.Amount);
        transaction.Commit();
    }

    public static void DeleteOrder(int orderId)
    {
        using SqliteConnection connection = OpenConnection();
        using SqliteTransaction transaction = connection.BeginTransaction();
        using SqliteCommand restore = connection.CreateCommand();
        restore.Transaction = transaction;
        restore.CommandText = """
            UPDATE StockItem
            SET AvailableAmount = AvailableAmount + (
                SELECT oi.Amount FROM OrderItem AS oi
                WHERE oi.OrderId = $orderId
                  AND oi.ProductId = StockItem.ProductId
                  AND oi.Size = StockItem.Size
            )
            WHERE EXISTS (
                SELECT 1 FROM OrderItem AS oi
                WHERE oi.OrderId = $orderId
                  AND oi.ProductId = StockItem.ProductId
                  AND oi.Size = StockItem.Size
            );
            """;
        restore.Parameters.AddWithValue("$orderId", orderId);
        restore.ExecuteNonQuery();
        using SqliteCommand delete = connection.CreateCommand();
        delete.Transaction = transaction;
        delete.CommandText = "DELETE FROM \"Order\" WHERE OrderId = $orderId;";
        delete.Parameters.AddWithValue("$orderId", orderId);
        if (delete.ExecuteNonQuery() != 1)
        {
            throw new InvalidOperationException("Выбранный заказ уже отсутствует.");
        }

        transaction.Commit();
    }

    public static void UpdateOrderDate(int orderId, DateTime date)
    {
        using SqliteConnection connection = OpenConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "UPDATE \"Order\" SET OrderDate = $date WHERE OrderId = $orderId;";
        command.Parameters.AddWithValue("$date", date.ToString("yyyy-MM-dd HH:mm:ss"));
        command.Parameters.AddWithValue("$orderId", orderId);
        if (command.ExecuteNonQuery() != 1)
        {
            throw new InvalidOperationException("Выбранный заказ уже отсутствует.");
        }
    }

    private static void AddOrderLine(
        SqliteConnection connection,
        SqliteTransaction transaction,
        int orderId,
        int productId,
        double size,
        int amount)
    {
        using SqliteCommand update = connection.CreateCommand();
        update.Transaction = transaction;
        update.CommandText = """
            UPDATE StockItem
            SET AvailableAmount = AvailableAmount - $amount
            WHERE ProductId = $productId AND Size = $size
              AND AvailableAmount >= $amount;
            """;
        update.Parameters.AddWithValue("$amount", amount);
        update.Parameters.AddWithValue("$productId", productId);
        update.Parameters.AddWithValue("$size", size);
        if (update.ExecuteNonQuery() != 1)
        {
            throw new InvalidOperationException("Для выбранного размера недостаточно пар. Обновите список размеров и укажите меньшее количество.");
        }

        using SqliteCommand insert = connection.CreateCommand();
        insert.Transaction = transaction;
        insert.CommandText = """
            INSERT INTO OrderItem (OrderId, ProductId, Size, Amount)
            VALUES ($orderId, $productId, $size, $amount)
            ON CONFLICT (OrderId, ProductId, Size)
            DO UPDATE SET Amount = Amount + excluded.Amount;
            """;
        insert.Parameters.AddWithValue("$orderId", orderId);
        insert.Parameters.AddWithValue("$productId", productId);
        insert.Parameters.AddWithValue("$size", size);
        insert.Parameters.AddWithValue("$amount", amount);
        insert.ExecuteNonQuery();
    }

    private static void AdjustStock(
        SqliteConnection connection,
        SqliteTransaction transaction,
        int productId,
        double size,
        int amount)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            UPDATE StockItem
            SET AvailableAmount = AvailableAmount + $amount
            WHERE ProductId = $productId AND Size = $size;
            """;
        command.Parameters.AddWithValue("$amount", amount);
        command.Parameters.AddWithValue("$productId", productId);
        command.Parameters.AddWithValue("$size", size);
        if (command.ExecuteNonQuery() != 1)
        {
            throw new InvalidOperationException("Не найдена складская позиция для возврата товара.");
        }
    }

    private static SqliteConnection OpenConnection()
    {
        SqliteConnection connection = new(ConnectionString);
        connection.Open();
        return connection;
    }

    private static Product ReadProduct(SqliteDataReader reader)
    {
        return new Product(
            reader.GetInt32(0),
            reader.GetString(1),
            reader.GetString(2),
            reader.GetString(3),
            reader.GetString(4),
            reader.IsDBNull(5) ? "" : reader.GetString(5),
            reader.GetString(6),
            reader.IsDBNull(7) ? "" : reader.GetString(7),
            reader.GetDecimal(8),
            reader.GetDecimal(9),
            reader.GetInt32(10));
    }

    private static void AddDiscountPeriod(
        out string previousMonthStart,
        out string currentMonthStart)
    {
        DateTime currentMonth = new(DateTime.Now.Year, DateTime.Now.Month, 1);
        previousMonthStart = currentMonth.AddMonths(-1).ToString("yyyy-MM-dd");
        currentMonthStart = currentMonth.ToString("yyyy-MM-dd");
    }
}
