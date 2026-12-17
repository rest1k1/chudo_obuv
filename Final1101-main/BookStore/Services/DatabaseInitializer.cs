using Microsoft.Data.SqlClient;
using System.IO;
using System.Text.RegularExpressions;

namespace BookStore.Services
{
    /// <summary>
    /// Создаёт и заполняет базу данных при первом запуске приложения.
    /// </summary>
    public static class DatabaseInitializer
    {
        private const string DatabaseName = "Final1101";

        private const string MasterConnectionString =
            @"Server=(localdb)\MSSQLLocalDB;Database=master;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true";

        /// <summary>
        /// Выполняет скрипт создания базы, если база или таблицы ещё не созданы.
        /// </summary>
        public static void InitializeIfNeeded()
        {
            string scriptPath = Path.Combine(
                AppContext.BaseDirectory,
                "db.sql");

            if (!File.Exists(scriptPath))
            {
                throw new FileNotFoundException(
                    "Не найден файл db.sql рядом с приложением.",
                    scriptPath);
            }

            using var connection =
                new SqlConnection(MasterConnectionString);
            connection.Open();

            using var databaseCommand =
                new SqlCommand(
                    "SELECT CASE WHEN DB_ID(@DatabaseName) IS NULL THEN 0 ELSE 1 END;",
                    connection);
            databaseCommand.Parameters.AddWithValue(
                "@DatabaseName",
                DatabaseName);

            bool databaseExists =
                Convert.ToInt32(databaseCommand.ExecuteScalar()) == 1;

            if (databaseExists &&
                HasProductsTable())
            {
                return;
            }

            string script = File.ReadAllText(scriptPath);
            string[] batches = Regex.Split(
                script,
                @"^\s*GO\s*(?:--.*)?$",
                RegexOptions.Multiline |
                RegexOptions.IgnoreCase);

            foreach (string batch in batches)
            {
                if (string.IsNullOrWhiteSpace(batch))
                {
                    continue;
                }

                using var command =
                    new SqlCommand(batch, connection)
                    {
                        CommandTimeout = 120
                    };
                command.ExecuteNonQuery();
            }
        }

        private static bool HasProductsTable()
        {
            using var databaseConnection =
                new SqlConnection(
                    new SqlConnectionStringBuilder(
                        MasterConnectionString)
                    {
                        InitialCatalog = DatabaseName
                    }.ConnectionString);
            databaseConnection.Open();

            using var command =
                new SqlCommand(
                    "SELECT CASE WHEN OBJECT_ID(N'dbo.Products', N'U') IS NULL THEN 0 ELSE 1 END;",
                    databaseConnection);

            return Convert.ToInt32(command.ExecuteScalar()) == 1;
        }
    }
}
