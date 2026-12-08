using AddsEats.Api.Constants;
using AddsEats.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AddsEats.Api.Data;

/// <summary>
/// Creates the demo data set on an empty database. Safe to call on every startup.
/// </summary>
public static class DbSeeder
{
    public static async Task SeedAsync(
        AppDbContext context,
        IPasswordHasher<User> passwordHasher,
        CancellationToken cancellationToken = default)
    {
        if (await context.Users.AnyAsync(cancellationToken))
        {
            return;
        }

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        var customer = new User
        {
            Id = 1,
            FullName = "Bonsa",
            Email = "bonsa@example.com",
            PhoneNumber = "0911111111",
            Role = Roles.Customer,
            IsVerified = true,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };
        customer.PasswordHash = passwordHasher.HashPassword(customer, "123456");

        var unverifiedCustomer = new User
        {
            Id = 2,
            FullName = "Melese",
            Email = "melese@example.com",
            PhoneNumber = "0922222222",
            Role = Roles.Customer,
            IsVerified = false,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };
        unverifiedCustomer.PasswordHash = passwordHasher.HashPassword(unverifiedCustomer, "123456");

        var admin = new User
        {
            Id = 3,
            FullName = "Admin",
            Email = "admin@addseats.local",
            PhoneNumber = "0900000000",
            Role = Roles.Admin,
            IsVerified = true,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };
        admin.PasswordHash = passwordHasher.HashPassword(admin, "123456");

        context.Users.AddRange(customer, unverifiedCustomer, admin);

        var restaurants = new List<Restaurant>
        {
            new() { Id = 1, Name = "Addis Ababa Restaurant", Description = "Classic Ethiopian dishes in the heart of Bole.", Address = "Bole", Phone = "555-1234", IsActive = true },
            new() { Id = 2, Name = "Blue Nile Restaurant", Description = "Fresh fish and lakeside favourites.", Address = "Ayat", Phone = "555-5678", IsActive = false },
            new() { Id = 3, Name = "Lucy Restaurant", Description = "Traditional meat and vegetarian platters.", Address = "Mexico", Phone = "555-9012", IsActive = true },
            new() { Id = 4, Name = "Ethio Restaurant", Description = "Home-style stews and clay-pot specials.", Address = "Megenagna", Phone = "555-3456", IsActive = true },
            new() { Id = 5, Name = "Tena Yistilign Restaurant", Description = "A neighbourhood favourite for kitfo and burgers.", Address = "Bole", Phone = "555-7890", IsActive = true },
            new() { Id = 6, Name = "Kategna Restaurant", Description = "Modern Ethiopian dining with a local twist.", Address = "Megenagna", Phone = "555-2345", IsActive = true },
            new() { Id = 7, Name = "Sishu Restaurant", Description = "Family-friendly grill and juice bar.", Address = "Bole", Phone = "555-6789", IsActive = false },
            new() { Id = 8, Name = "Abay Restaurant", Description = "Hearty portions and traditional coffee.", Address = "Megenagna", Phone = "555-0123", IsActive = true },
            new() { Id = 9, Name = "Fendika Restaurant", Description = "Food, music, and cultural evenings.", Address = "Mexico", Phone = "555-4567", IsActive = false },
            new() { Id = 10, Name = "Doro Wat Restaurant", Description = "Specialists in slow-cooked doro wat.", Address = "Megenagna", Phone = "555-8901", IsActive = true },
            new() { Id = 11, Name = "Injera Restaurant", Description = "Fresh injera and fasting combos.", Address = "Mexico", Phone = "555-2345", IsActive = true },
            new() { Id = 12, Name = "Bunna Restaurant", Description = "Coffee, pastries, and light meals.", Address = "Ayat", Phone = "555-6789", IsActive = true }
        };

        var menuItems = new List<MenuItem>
        {
            new() { Id = 1, RestaurantId = 1, Name = "Doro Wat", Description = "Spicy chicken stew with boiled egg", Price = 250.0m, Category = "Traditional" },
            new() { Id = 2, RestaurantId = 1, Name = "Kitfo", Description = "Minced raw beef seasoned with mitmita and spiced butter", Price = 300.0m, Category = "Traditional" },
            new() { Id = 3, RestaurantId = 1, Name = "Injera Firfir", Description = "Shredded injera sautéed in berbere and spiced butter", Price = 150.0m, Category = "Traditional" },
            new() { Id = 4, RestaurantId = 2, Name = "Fish Dullet", Description = "Minced tilapia sautéed with onions and chili", Price = 220.0m, Category = "Seafood" },
            new() { Id = 5, RestaurantId = 2, Name = "Fried Whole Fish", Description = "Crispy whole tilapia served with spicy dip", Price = 320.0m, Category = "Seafood" },
            new() { Id = 6, RestaurantId = 3, Name = "Tibs", Description = "Sautéed beef strips with rosemary and peppers", Price = 280.0m, Category = "Meat" },
            new() { Id = 7, RestaurantId = 3, Name = "Veggie Combo", Description = "Assorted fasting dishes with shiro, lentils, and collard greens", Price = 200.0m, Category = "Vegetarian" },
            new() { Id = 8, RestaurantId = 4, Name = "Shiro Tegabino", Description = "Slow-cooked spiced chickpea stew in clay pot", Price = 160.0m, Category = "Vegetarian" },
            new() { Id = 9, RestaurantId = 4, Name = "Gomen Besiga", Description = "Collard greens stewed with beef cubes", Price = 230.0m, Category = "Meat" },
            new() { Id = 10, RestaurantId = 5, Name = "Special Kitfo", Description = "Served with ayib and gomen kitfo", Price = 350.0m, Category = "Traditional" },
            new() { Id = 11, RestaurantId = 5, Name = "Bole Burger", Description = "Beef burger with house special sauce", Price = 180.0m, Category = "Fast Food" },
            new() { Id = 12, RestaurantId = 6, Name = "Chikina Tibs", Description = "Tender beef fillet tips sautéed with onions and awaze", Price = 310.0m, Category = "Meat" },
            new() { Id = 13, RestaurantId = 12, Name = "Traditional Coffee", Description = "Freshly roasted Ethiopian jebena coffee", Price = 50.0m, Category = "Beverage" },
            new() { Id = 14, RestaurantId = 12, Name = "Macchiato", Description = "Double shot espresso with steamed milk foam", Price = 60.0m, Category = "Beverage" }
        };

        var now = DateTime.UtcNow;

        var firstOrder = new Order
        {
            Id = 1,
            RestaurantId = 1,
            CustomerId = 1,
            CustomerName = customer.FullName,
            CustomerPhone = customer.PhoneNumber,
            DeliveryAddress = "Bole, Addis Ababa",
            Status = OrderStatus.Delivered,
            OrderDate = now.AddDays(-2),
            UpdatedAtUtc = now.AddDays(-2),
            Items =
            {
                new OrderItem { MenuItemId = 1, MenuItemName = "Doro Wat", UnitPrice = 250.0m, Quantity = 2 },
                new OrderItem { MenuItemId = 3, MenuItemName = "Injera Firfir", UnitPrice = 150.0m, Quantity = 1 }
            }
        };
        firstOrder.TotalAmount = firstOrder.Items.Sum(i => i.UnitPrice * i.Quantity);

        var secondOrder = new Order
        {
            Id = 2,
            RestaurantId = 1,
            CustomerId = 2,
            CustomerName = unverifiedCustomer.FullName,
            CustomerPhone = unverifiedCustomer.PhoneNumber,
            DeliveryAddress = "Ayat, Addis Ababa",
            Status = OrderStatus.Pending,
            OrderDate = now.AddHours(-3),
            UpdatedAtUtc = now.AddHours(-3),
            Items =
            {
                new OrderItem { MenuItemId = 2, MenuItemName = "Kitfo", UnitPrice = 300.0m, Quantity = 3 }
            }
        };
        secondOrder.TotalAmount = secondOrder.Items.Sum(i => i.UnitPrice * i.Quantity);

        context.Restaurants.AddRange(restaurants);
        context.MenuItems.AddRange(menuItems);
        context.Orders.AddRange(firstOrder, secondOrder);

        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
