using Microsoft.EntityFrameworkCore;
using SmartCanteen.API.Models;

namespace SmartCanteen.API.Data;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<FoodItem> FoodItems => Set<FoodItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("canteen");

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("Users");
            entity.HasKey(user => user.UserId);
            entity.Property(user => user.FullName).HasMaxLength(120).IsRequired();
            entity.Property(user => user.Email).HasMaxLength(256).IsRequired();
            entity.Property(user => user.NormalizedEmail).HasMaxLength(256).IsRequired();
            entity.Property(user => user.PasswordHash).HasMaxLength(500).IsRequired();
            entity.Property(user => user.PhoneNumber).HasMaxLength(20);
            entity.Property(user => user.Role).HasMaxLength(30).IsRequired();
            entity.HasIndex(user => user.NormalizedEmail).IsUnique();
            entity.HasIndex(user => new { user.Role, user.IsActive });
        });

        modelBuilder.Entity<Category>(entity =>
        {
            entity.ToTable("Categories");
            entity.HasKey(category => category.CategoryId);
            entity.Property(category => category.CategoryName).HasMaxLength(80).IsRequired();
            entity.Property(category => category.Description).HasMaxLength(500);
            entity.HasIndex(category => category.CategoryName).IsUnique();
            entity.HasIndex(category => category.IsActive);
        });

        modelBuilder.Entity<FoodItem>(entity =>
        {
            entity.ToTable("FoodItems", table =>
            {
                table.HasCheckConstraint("CK_FoodItems_Price", "[Price] > 0");
                table.HasCheckConstraint("CK_FoodItems_PreparationTime", "[PreparationTimeMinutes] BETWEEN 1 AND 480");
            });
            entity.HasKey(item => item.FoodItemId);
            entity.Property(item => item.Name).HasMaxLength(120).IsRequired();
            entity.Property(item => item.Description).HasMaxLength(1000);
            entity.Property(item => item.Price).HasPrecision(10, 2);
            entity.Property(item => item.ImageUrl).HasMaxLength(1000);
            entity.HasIndex(item => new { item.CategoryId, item.IsActive, item.IsAvailable });
            entity.HasIndex(item => item.Name);
            entity.HasOne(item => item.Category)
                .WithMany(category => category.FoodItems)
                .HasForeignKey(item => item.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
