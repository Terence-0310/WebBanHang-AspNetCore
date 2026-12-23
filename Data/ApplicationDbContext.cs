using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using WebBanHang.Models;
namespace WebBanHang.Data;
public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<ProductImage> ProductImages => Set<ProductImage>();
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
