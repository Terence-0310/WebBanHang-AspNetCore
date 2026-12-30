using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using WebBanHang.Models;
namespace WebBanHang.Data;
public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<ProductImage> ProductImages => Set<ProductImage>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderDetail> OrderDetails => Set<OrderDetail>();
    public DbSet<OrderHistory> OrderHistories => Set<OrderHistory>();
    public DbSet<Coupon> Coupons => Set<Coupon>();
    public DbSet<UserCart> UserCarts => Set<UserCart>();
    public DbSet<UserCartItem> UserCartItems => Set<UserCartItem>();
    public DbSet<PaymentTransaction> PaymentTransactions => Set<PaymentTransaction>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Bắt buộc: để Identity cấu hình các bảng AspNetUsers, AspNetRoles, ...
        base.OnModelCreating(modelBuilder);
        // Không cho xóa danh mục đang có sản phẩm
        modelBuilder.Entity<Product>()
            .HasOne(p => p.Category)
            .WithMany(c => c.Products)
            .HasForeignKey(p => p.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);
        // Xóa mềm: mọi truy vấn tự động bỏ qua sản phẩm đã xóa
        modelBuilder.Entity<Product>().HasQueryFilter(p => !p.IsDeleted);
        // Ảnh phụ của sản phẩm đã xóa cũng bị ẩn theo (tránh cảnh báo quan hệ bắt buộc có filter)
        modelBuilder.Entity<ProductImage>().HasQueryFilter(i => !i.Product!.IsDeleted);
        // Giữ lại đơn hàng khi tài khoản hoặc mã giảm giá bị xóa: khóa ngoại chuyển thành NULL
        modelBuilder.Entity<Order>()
            .HasOne(o => o.User).WithMany().HasForeignKey(o => o.UserId).OnDelete(DeleteBehavior.SetNull);
        // Không cho xóa hẳn sản phẩm đã có trong đơn hàng, để không mất lịch sử giao dịch
        modelBuilder.Entity<OrderDetail>()
            .HasOne(d => d.Product).WithMany().HasForeignKey(d => d.ProductId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Order>()
            .HasOne(o => o.Coupon).WithMany().HasForeignKey(o => o.CouponId).OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<Order>().HasIndex(o => o.PaymentCode).IsUnique();
        modelBuilder.Entity<PaymentTransaction>().HasIndex(t => t.TransactionId).IsUnique();
        modelBuilder.Entity<Coupon>().HasIndex(c => c.Code).IsUnique();
        modelBuilder.Entity<Coupon>().HasIndex(c => c.RewardForOrderId).IsUnique();
        modelBuilder.Entity<Coupon>().HasIndex(c => c.UserId);
        modelBuilder.Entity<Coupon>().Property(c => c.IsPublic).HasDefaultValue(true).HasSentinel(true);   // mã đã có trước đó vẫn hiện
        // Mỗi tài khoản một giỏ; mỗi sản phẩm chỉ một dòng trong giỏ. Xóa tài khoản thì giỏ xóa theo.
        modelBuilder.Entity<UserCart>()
            .HasOne(c => c.User).WithOne().HasForeignKey<UserCart>(c => c.UserId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<UserCart>()
            .HasMany(c => c.Items).WithOne().HasForeignKey(i => i.UserId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<UserCartItem>().HasIndex(i => new { i.UserId, i.ProductId }).IsUnique();
        modelBuilder.Entity<UserCartItem>().HasQueryFilter(i => !i.Product!.IsDeleted);
        // Dữ liệu mẫu cho bảng Categories
        var seedTime = new DateTime(2026, 1, 1);
        modelBuilder.Entity<Category>().HasData(
            new Category { Id = 1, Name = "Laptop", CreatedAt = seedTime, UpdatedAt = seedTime },
            new Category { Id = 2, Name = "Điện thoại", CreatedAt = seedTime, UpdatedAt = seedTime },
            new Category { Id = 3, Name = "Phụ kiện", CreatedAt = seedTime, UpdatedAt = seedTime });
    }
    // Tự động ghi thời gian tạo/cập nhật cho các thực thể IAuditable
    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.Now;
        foreach (var entry in ChangeTracker.Entries<IAuditable>())
        {
            if (entry.State == EntityState.Added)
                entry.Entity.CreatedAt = now;
            if (entry.State is EntityState.Added or EntityState.Modified)
                entry.Entity.UpdatedAt = now;
        }
        return await base.SaveChangesAsync(cancellationToken);
    }
}
