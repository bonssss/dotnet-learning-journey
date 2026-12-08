using AddsEats.Api.Constants;
using AddsEats.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace AddsEats.Api.Data;

/// <summary>
/// EF Core unit of work for AddsEats.
/// </summary>
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();

    public DbSet<Restaurant> Restaurants => Set<Restaurant>();

    public DbSet<MenuItem> MenuItems => Set<MenuItem>();

    public DbSet<Order> Orders => Set<Order>();

    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<FileAsset> FileAssets => Set<FileAsset>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(entity =>
        {
            entity.Property(u => u.FullName).HasMaxLength(150).IsRequired();
            entity.Property(u => u.Email).HasMaxLength(256).IsRequired();
            entity.Property(u => u.PhoneNumber).HasMaxLength(20).IsRequired();
            entity.Property(u => u.PasswordHash).HasMaxLength(500).IsRequired();
            entity.Property(u => u.Role).HasMaxLength(32).IsRequired().HasDefaultValue(Roles.Customer);

            entity.HasIndex(u => u.Email).IsUnique();
            entity.HasIndex(u => u.PhoneNumber).IsUnique();
        });

        modelBuilder.Entity<Restaurant>(entity =>
        {
            entity.Property(r => r.Name).HasMaxLength(150).IsRequired();
            entity.Property(r => r.Description).HasMaxLength(1000);
            entity.Property(r => r.Address).HasMaxLength(200).IsRequired();
            entity.Property(r => r.Phone).HasMaxLength(32).IsRequired();
            entity.Property(r => r.ImageUrl).HasMaxLength(500);

            entity.HasIndex(r => r.Address);
            entity.HasIndex(r => r.IsActive);
        });

        modelBuilder.Entity<MenuItem>(entity =>
        {
            entity.Property(m => m.Name).HasMaxLength(150).IsRequired();
            entity.Property(m => m.Description).HasMaxLength(1000);
            entity.Property(m => m.Category).HasMaxLength(64).IsRequired();
            entity.Property(m => m.Price).HasPrecision(18, 2);

            entity.HasOne(m => m.Restaurant)
                .WithMany(r => r.MenuItems)
                .HasForeignKey(m => m.RestaurantId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(m => m.RestaurantId);
            entity.HasIndex(m => new { m.RestaurantId, m.Name });
        });

        modelBuilder.Entity<Order>(entity =>
        {
            entity.Property(o => o.CustomerName).HasMaxLength(150).IsRequired();
            entity.Property(o => o.CustomerPhone).HasMaxLength(20).IsRequired();
            entity.Property(o => o.DeliveryAddress).HasMaxLength(300).IsRequired();
            entity.Property(o => o.TotalAmount).HasPrecision(18, 2);
            entity.Property(o => o.Status)
                .HasConversion<string>()
                .HasMaxLength(32)
                .IsRequired();

            entity.HasOne(o => o.Restaurant)
                .WithMany(r => r.Orders)
                .HasForeignKey(o => o.RestaurantId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(o => o.Customer)
                .WithMany(u => u.Orders)
                .HasForeignKey(o => o.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(o => o.CustomerId);
            entity.HasIndex(o => o.RestaurantId);
            entity.HasIndex(o => o.Status);
            entity.HasIndex(o => o.OrderDate);
        });

        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.Property(i => i.MenuItemName).HasMaxLength(150).IsRequired();
            entity.Property(i => i.UnitPrice).HasPrecision(18, 2);

            entity.HasOne(i => i.Order)
                .WithMany(o => o.Items)
                .HasForeignKey(i => i.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(i => i.MenuItem)
                .WithMany()
                .HasForeignKey(i => i.MenuItemId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(i => i.OrderId);
        });

        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.Property(t => t.TokenHash).HasMaxLength(128).IsRequired();
            entity.Property(t => t.ReplacedByTokenHash).HasMaxLength(128);

            entity.HasOne(t => t.User)
                .WithMany(u => u.RefreshTokens)
                .HasForeignKey(t => t.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(t => t.TokenHash).IsUnique();
            entity.HasIndex(t => t.UserId);
        });

        modelBuilder.Entity<FileAsset>(entity =>
        {
            entity.Property(f => f.FileName).HasMaxLength(128).IsRequired();
            entity.Property(f => f.OriginalFileName).HasMaxLength(260).IsRequired();
            entity.Property(f => f.ContentType).HasMaxLength(128).IsRequired();

            entity.HasOne(f => f.Owner)
                .WithMany(u => u.Files)
                .HasForeignKey(f => f.OwnerId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(f => f.FileName).IsUnique();
            entity.HasIndex(f => f.OwnerId);
        });
    }
}
