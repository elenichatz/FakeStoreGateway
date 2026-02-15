using FakeStoreGateway.Api.AsyncProcessing;
using FakeStoreGateway.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace FakeStoreGateway.Api.Infrastructure.Persistence;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<BackgroundOperationEntity> BackgroundOperations => Set<BackgroundOperationEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ConfigureProduct(modelBuilder.Entity<Product>());
        ConfigureAccount(modelBuilder.Entity<Account>());
        ConfigureOrder(modelBuilder.Entity<Order>());
        ConfigureOrderItem(modelBuilder.Entity<OrderItem>());
        ConfigureBackgroundOperation(modelBuilder.Entity<BackgroundOperationEntity>());
    }

    private static void ConfigureProduct(Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<Product> product)
    {
        product.ToTable("Products");
        product.HasKey(p => p.Id);

        product.Property(p => p.Title).HasMaxLength(500).IsRequired();
        product.Property(p => p.Description).HasMaxLength(2000).IsRequired();
        product.Property(p => p.Category).HasMaxLength(255).IsRequired();
        product.Property(p => p.Image).HasMaxLength(2048).IsRequired();
        product.Property(p => p.Price).HasPrecision(18, 2);
        product.Property(p => p.CreatedAtUtc).IsRequired();
        product.Property(p => p.LastSyncedAtUtc).IsRequired();

        product.HasIndex(p => p.VendorProductId).IsUnique();
    }

    private static void ConfigureAccount(Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<Account> account)
    {
        account.ToTable("Accounts");
        account.HasKey(a => a.Id);

        account.Property(a => a.Email).HasMaxLength(320).IsRequired();
        account.Property(a => a.FirstName).HasMaxLength(255).IsRequired();
        account.Property(a => a.LastName).HasMaxLength(255).IsRequired();
        account.Property(a => a.CreatedAtUtc).IsRequired();
        account.Property(a => a.UpdatedAtUtc).IsRequired();

        account.HasIndex(a => a.VendorUserId).IsUnique();
        account.HasIndex(a => a.Email).IsUnique();
    }

    private static void ConfigureOrder(Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<Order> order)
    {
        order.ToTable("Orders");
        order.HasKey(o => o.Id);

        order.Property(o => o.IdempotencyKey).HasMaxLength(100).IsRequired();
        order.Property(o => o.RequestPayloadHash).HasMaxLength(128).IsRequired();
        order.Property(o => o.Status).IsRequired();
        order.Property(o => o.SubtotalAmount).HasPrecision(18, 2);
        order.Property(o => o.DiscountAmount).HasPrecision(18, 2);
        order.Property(o => o.TotalAmount).HasPrecision(18, 2);
        order.Property(o => o.CreatedAtUtc).IsRequired();
        order.Property(o => o.UpdatedAtUtc).IsRequired();

        order.HasIndex(o => new { o.AccountId, o.IdempotencyKey }).IsUnique();

        order.HasOne(o => o.Account)
            .WithMany(a => a.Orders)
            .HasForeignKey(o => o.AccountId)
            .OnDelete(DeleteBehavior.Cascade);

        order.ToTable(t =>
        {
            t.HasCheckConstraint("CK_Orders_SubtotalAmount_NonNegative", "\"SubtotalAmount\" >= 0");
            t.HasCheckConstraint("CK_Orders_DiscountAmount_NonNegative", "\"DiscountAmount\" >= 0");
            t.HasCheckConstraint("CK_Orders_TotalAmount_NonNegative", "\"TotalAmount\" >= 0");
            t.HasCheckConstraint("CK_Orders_DiscountAmount_Le_Subtotal", "\"DiscountAmount\" <= \"SubtotalAmount\"");
        });
    }

    private static void ConfigureOrderItem(Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<OrderItem> orderItem)
    {
        orderItem.ToTable("OrderItems");
        orderItem.HasKey(oi => oi.Id);

        orderItem.Property(oi => oi.Quantity).IsRequired();
        orderItem.Property(oi => oi.UnitPrice).HasPrecision(18, 2);
        orderItem.Property(oi => oi.LineTotal).HasPrecision(18, 2);

        orderItem.HasIndex(oi => new { oi.OrderId, oi.ProductId }).IsUnique();

        orderItem.HasOne(oi => oi.Order)
            .WithMany(o => o.Items)
            .HasForeignKey(oi => oi.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        orderItem.HasOne(oi => oi.Product)
            .WithMany(p => p.OrderItems)
            .HasForeignKey(oi => oi.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        orderItem.ToTable(t =>
        {
            t.HasCheckConstraint("CK_OrderItems_Quantity_Positive", "\"Quantity\" > 0");
            t.HasCheckConstraint("CK_OrderItems_UnitPrice_NonNegative", "\"UnitPrice\" >= 0");
            t.HasCheckConstraint("CK_OrderItems_LineTotal_NonNegative", "\"LineTotal\" >= 0");
        });
    }

    private static void ConfigureBackgroundOperation(
        Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<BackgroundOperationEntity> operation)
    {
        operation.ToTable("BackgroundOperations");
        operation.HasKey(x => x.Id);

        operation.Property(x => x.Type).HasMaxLength(100).IsRequired();
        operation.Property(x => x.PayloadJson).IsRequired();
        operation.Property(x => x.Status).IsRequired();
        operation.Property(x => x.SubmittedAtUtc).IsRequired();
        operation.Property(x => x.AttemptCount).IsRequired();
        operation.Property(x => x.NextAttemptAtUtc);

        operation.HasIndex(x => new { x.Status, x.NextAttemptAtUtc, x.SubmittedAtUtc });
    }
}
