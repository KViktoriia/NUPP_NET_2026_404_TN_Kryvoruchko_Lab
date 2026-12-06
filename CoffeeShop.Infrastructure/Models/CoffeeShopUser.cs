using Microsoft.AspNetCore.Identity;

namespace CoffeeShop.Infrastructure.Models;

/// <summary>
/// Сутність користувача системи CoffeeShop на базі ASP.NET Core Identity
/// </summary>
public class CoffeeShopUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
    public int BonusPoints { get; set; } = 0;
    public DateTime RegisteredAt { get; set; } = DateTime.UtcNow;
}
