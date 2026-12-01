using Microsoft.EntityFrameworkCore;
using SmartCanteen.API.Models;

namespace SmartCanteen.API.Data;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<FoodItem> FoodItems => Set<FoodItem>();
    public DbSet<CanteenTable> CanteenTables => Set<CanteenTable>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<QueueSequence> QueueSequences => Set<QueueSequence>();
    public DbSet<QueueEntry> QueueEntries => Set<QueueEntry>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<Review> Reviews => Set<Review>();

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

        modelBuilder.Entity<CanteenTable>(entity =>
        {
            entity.ToTable("CanteenTables", table =>
            {
                table.HasCheckConstraint("CK_CanteenTables_Capacity", "[Capacity] BETWEEN 1 AND 30");
            });
            entity.HasKey(table => table.TableId);
            entity.Property(table => table.TableNumber).HasMaxLength(30).IsRequired();
            entity.Property(table => table.QrTokenHash).HasMaxLength(32).IsFixedLength().IsRequired();
            entity.HasIndex(table => table.TableNumber).IsUnique();
            entity.HasIndex(table => table.QrTokenHash).IsUnique();
            entity.HasIndex(table => table.IsActive);
        });

        modelBuilder.Entity<Order>(entity =>
        {
            entity.ToTable("Orders", table =>
            {
                table.HasCheckConstraint("CK_Orders_TotalAmount", "[TotalAmount] > 0");
                table.HasCheckConstraint("CK_Orders_OrderType", "[OrderType] IN ('Takeaway', 'PreOrder', 'DineIn')");
                table.HasCheckConstraint("CK_Orders_OrderStatus", "[OrderStatus] IN ('Pending', 'Accepted', 'Preparing', 'Ready', 'Served', 'Collected', 'Cancelled')");
                table.HasCheckConstraint("CK_Orders_PaymentStatus", "[PaymentStatus] IN ('Pending', 'Paid', 'Failed', 'Refunded')");
                table.HasCheckConstraint("CK_Orders_DineInTable", "([OrderType] <> 'DineIn' AND [TableId] IS NULL) OR ([OrderType] = 'DineIn' AND [TableId] IS NOT NULL)");
                table.HasCheckConstraint("CK_Orders_Owner", "([UserId] IS NOT NULL) OR ([OrderType] = 'DineIn' AND [GuestAccessTokenHash] IS NOT NULL)");
            });
            entity.HasKey(order => order.OrderId);
            entity.Property(order => order.OrderNumber).HasMaxLength(30).IsRequired();
            entity.Property(order => order.TableNumber).HasMaxLength(30);
            entity.Property(order => order.GuestName).HasMaxLength(120);
            entity.Property(order => order.GuestAccessTokenHash).HasMaxLength(32).IsFixedLength();
            entity.Property(order => order.OrderType).HasMaxLength(20).IsRequired();
            entity.Property(order => order.TotalAmount).HasPrecision(10, 2);
            entity.Property(order => order.OrderStatus).HasMaxLength(20).IsRequired();
            entity.Property(order => order.PaymentStatus).HasMaxLength(20).IsRequired();
            entity.Property(order => order.PaymentMethod).HasMaxLength(30).IsRequired();
            entity.Property(order => order.CustomerNote).HasMaxLength(500);
            entity.HasIndex(order => order.OrderNumber).IsUnique();
            entity.HasIndex(order => new { order.UserId, order.CreatedAt });
            entity.HasIndex(order => new { order.OrderStatus, order.CreatedAt });
            entity.HasIndex(order => new { order.TableId, order.OrderStatus });
            entity.HasOne(order => order.User)
                .WithMany()
                .HasForeignKey(order => order.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(order => order.Table)
                .WithMany()
                .HasForeignKey(order => order.TableId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.ToTable("OrderItems", table =>
            {
                table.HasCheckConstraint("CK_OrderItems_Quantity", "[Quantity] BETWEEN 1 AND 20");
                table.HasCheckConstraint("CK_OrderItems_UnitPrice", "[UnitPrice] > 0");
                table.HasCheckConstraint("CK_OrderItems_Subtotal", "[Subtotal] > 0");
                table.HasCheckConstraint("CK_OrderItems_PreparationTime", "[PreparationTimeMinutes] BETWEEN 1 AND 480");
            });
            entity.HasKey(item => item.OrderItemId);
            entity.Property(item => item.FoodItemName).HasMaxLength(120).IsRequired();
            entity.Property(item => item.UnitPrice).HasPrecision(10, 2);
            entity.Property(item => item.Subtotal).HasPrecision(10, 2);
            entity.Property(item => item.Customization).HasMaxLength(500);
            entity.HasIndex(item => item.OrderId);
            entity.HasOne(item => item.Order)
                .WithMany(order => order.Items)
                .HasForeignKey(item => item.OrderId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(item => item.FoodItem)
                .WithMany()
                .HasForeignKey(item => item.FoodItemId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<QueueSequence>(entity =>
        {
            entity.ToTable("QueueSequence", table =>
            {
                table.HasCheckConstraint("CK_QueueSequence_Singleton", "[Id] = 1");
                table.HasCheckConstraint("CK_QueueSequence_NextValue", "[NextValue] >= 1");
            });
            entity.HasKey(seq => seq.Id);
            entity.Property(seq => seq.Id).ValueGeneratedNever();
            entity.HasData(new QueueSequence { Id = 1, NextValue = 1 });
        });

        modelBuilder.Entity<QueueEntry>(entity =>
        {
            entity.ToTable("QueueEntries", table =>
            {
                table.HasCheckConstraint(
                    "CK_QueueEntries_Status",
                    "[QueueStatus] IN ('Waiting', 'InProgress', 'Ready', 'Completed', 'Cancelled')");
                table.HasCheckConstraint("CK_QueueEntries_SequenceNumber", "[SequenceNumber] >= 1");
            });
            entity.HasKey(entry => entry.QueueEntryId);
            entity.Property(entry => entry.QueueToken).HasMaxLength(20).IsRequired();
            entity.Property(entry => entry.QueueStatus).HasMaxLength(20).IsRequired();
            entity.HasIndex(entry => entry.OrderId).IsUnique();
            entity.HasIndex(entry => entry.QueueToken).IsUnique();
            entity.HasIndex(entry => entry.SequenceNumber).IsUnique();
            entity.HasIndex(entry => new { entry.QueueStatus, entry.SequenceNumber });
            entity.HasOne(entry => entry.Order)
                .WithOne(order => order.QueueEntry)
                .HasForeignKey<QueueEntry>(entry => entry.OrderId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Payment>(entity =>
        {
            entity.ToTable("Payments", table =>
            {
                table.HasCheckConstraint("CK_Payments_Amount", "[Amount] > 0");
                table.HasCheckConstraint("CK_Payments_Status", "[PaymentStatus] IN ('Pending', 'Paid', 'Failed', 'Refunded')");
            });
            entity.HasKey(payment => payment.PaymentId);
            entity.Property(payment => payment.Amount).HasPrecision(10, 2);
            entity.Property(payment => payment.PaymentMethod).HasMaxLength(30).IsRequired();
            entity.Property(payment => payment.PaymentStatus).HasMaxLength(20).IsRequired();
            entity.Property(payment => payment.Provider).HasMaxLength(30).IsRequired();
            entity.Property(payment => payment.ProviderOrderId).HasMaxLength(100);
            entity.Property(payment => payment.TransactionReference).HasMaxLength(120);
            entity.HasIndex(payment => new { payment.OrderId, payment.CreatedAt });
            entity.HasIndex(payment => payment.ProviderOrderId)
                .IsUnique()
                .HasFilter("[ProviderOrderId] IS NOT NULL");
            entity.HasIndex(payment => payment.TransactionReference)
                .IsUnique()
                .HasFilter("[TransactionReference] IS NOT NULL");
            entity.HasOne(payment => payment.Order)
                .WithMany()
                .HasForeignKey(payment => payment.OrderId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Notification>(entity =>
        {
            entity.ToTable("Notifications");
            entity.HasKey(notification => notification.NotificationId);
            entity.Property(notification => notification.Message).HasMaxLength(500).IsRequired();
            entity.HasIndex(notification => new { notification.UserId, notification.IsRead, notification.CreatedAt });
            entity.HasIndex(notification => notification.OrderId);
            entity.HasOne(notification => notification.User)
                .WithMany()
                .HasForeignKey(notification => notification.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(notification => notification.Order)
                .WithMany()
                .HasForeignKey(notification => notification.OrderId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Review>(entity =>
        {
            entity.ToTable("Reviews", table =>
            {
                table.HasCheckConstraint("CK_Reviews_Rating", "[Rating] BETWEEN 1 AND 5");
            });
            entity.HasKey(review => review.ReviewId);
            entity.Property(review => review.Comment).HasMaxLength(1000);
            entity.HasIndex(review => new { review.UserId, review.FoodItemId }).IsUnique();
            entity.HasIndex(review => new { review.FoodItemId, review.CreatedAt });
            entity.HasOne(review => review.User)
                .WithMany()
                .HasForeignKey(review => review.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(review => review.FoodItem)
                .WithMany()
                .HasForeignKey(review => review.FoodItemId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
