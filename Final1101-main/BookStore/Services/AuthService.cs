using BookStore.Data;
using BookStore.Models;
using Microsoft.EntityFrameworkCore;

namespace BookStore.Services;

/// <summary>
/// Сервис авторизации.
/// </summary>
public class AuthService
{
    /// <summary>
    /// Авторизация пользователя.
    /// </summary>
    public User? Login(
        string login,
        string password)
    {
        using AppDbContext context = new();

        return context.Users
            .Include(user => user.RoleInfo)
            .FirstOrDefault(user =>
                user.Login == login &&
                user.Password == password);
    }
}