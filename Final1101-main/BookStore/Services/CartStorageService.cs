using BookStore.Data;
using BookStore.Models;
using System.Text.Json;
using System.IO;

namespace BookStore.Services
{
    /// <summary>
    /// Сервис сохранения корзины пользователя.
    /// </summary>
    public static class CartStorageService
    {
        /// <summary>
        /// Получает путь файла корзины.
        /// </summary>
        private static string GetCartFilePath()
        {
            string login =
                LoginWindow.CurrentUser?.Login ?? "guest";

            string cartDirectory = Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData),
                "Final1101",
                "carts");

            Directory.CreateDirectory(cartDirectory);

            return Path.Combine(
                cartDirectory,
                $"cart_{Uri.EscapeDataString(login)}.json");
        }

        /// <summary>
        /// Сохраняет корзину.
        /// </summary>
        public static void SaveCart()
        {
            string json =
                JsonSerializer.Serialize(Cart.Items);

            File.WriteAllText(
                GetCartFilePath(),
                json);
        }

        /// <summary>
        /// Загружает корзину.
        /// </summary>
        public static void LoadCart()
        {
            Cart.Items.Clear();

            string path = GetCartFilePath();

            if (!File.Exists(path))
            {
                return;
            }

            string json =
                File.ReadAllText(path);

            List<CartItem>? items =
                JsonSerializer.Deserialize<List<CartItem>>(json);

            if (items == null)
            {
                throw new InvalidDataException(
                    "Не удалось прочитать сохранённую корзину.");
            }

            foreach (CartItem item in items)
            {
                Cart.Items.Add(item);
            }
        }

        /// <summary>
        /// Очищает корзину.
        /// </summary>
        public static void ClearCart()
        {
            string path = GetCartFilePath();

            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }
}
