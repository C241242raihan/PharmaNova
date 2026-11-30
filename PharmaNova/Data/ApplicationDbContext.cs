using Microsoft.EntityFrameworkCore;
using PharmaNova.Models;

namespace PharmaNova.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Company> Companies => Set<Company>();
        public DbSet<UserRole> UserRoles => Set<UserRole>();
        public DbSet<UserInfo> UserInfos => Set<UserInfo>();
        public DbSet<Menu> Menus => Set<Menu>();
        public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
        public DbSet<ShopSetting> ShopSettings => Set<ShopSetting>();
        public DbSet<Category> Categories => Set<Category>();
        public DbSet<MedicineType> MedicineTypes => Set<MedicineType>();
        public DbSet<Unit> Units => Set<Unit>();
        public DbSet<Generic> Generics => Set<Generic>();
        public DbSet<Manufacturer> Manufacturers => Set<Manufacturer>();
        public DbSet<Medicine> Medicines => Set<Medicine>();
        public DbSet<StockBatch> StockBatches => Set<StockBatch>();
        public DbSet<PaymentMethod> PaymentMethods => Set<PaymentMethod>();
        public DbSet<Sale> Sales => Set<Sale>();
        public DbSet<SaleItem> SaleItems => Set<SaleItem>();
        public DbSet<SaleItemBatch> SaleItemBatches => Set<SaleItemBatch>();
        public DbSet<StockMovement> StockMovements => Set<StockMovement>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<UserInfo>()
                .HasIndex(u => u.Username)
                .IsUnique();

            modelBuilder.Entity<UserRole>()
                .HasIndex(r => r.RoleName)
                .IsUnique();

            modelBuilder.Entity<Menu>()
                .HasIndex(m => m.Code)
                .IsUnique();

            modelBuilder.Entity<RolePermission>()
                .HasIndex(p => new { p.UserRoleId, p.MenuId })
                .IsUnique();

            modelBuilder.Entity<Category>()
                .HasIndex(c => c.Name)
                .IsUnique();

            modelBuilder.Entity<MedicineType>()
                .HasIndex(x => x.Name)
                .IsUnique();

            modelBuilder.Entity<Unit>()
                .HasIndex(x => x.Name)
                .IsUnique();

            modelBuilder.Entity<Generic>()
                .HasIndex(x => x.Name)
                .IsUnique();

            modelBuilder.Entity<Manufacturer>()
                .HasIndex(x => x.Name)
                .IsUnique();

            modelBuilder.Entity<UserInfo>()
                .HasOne(u => u.Company)
                .WithMany(c => c.Users)
                .HasForeignKey(u => u.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<UserInfo>()
                .HasOne(u => u.UserRole)
                .WithMany(r => r.Users)
                .HasForeignKey(u => u.UserRoleId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<RolePermission>()
                .HasOne(p => p.UserRole)
                .WithMany()
                .HasForeignKey(p => p.UserRoleId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<RolePermission>()
                .HasOne(p => p.Menu)
                .WithMany(m => m.RolePermissions)
                .HasForeignKey(p => p.MenuId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ShopSetting>()
                .Property(s => s.DefaultVatPercent)
                .HasPrecision(5, 2);

            modelBuilder.Entity<Medicine>(entity =>
            {
                entity.Property(m => m.SellingPrice).HasPrecision(18, 2);

                entity.HasIndex(m => m.Name);

                entity.HasIndex(m => m.Barcode)
                    .IsUnique()
                    .HasFilter("\"Barcode\" IS NOT NULL");

                entity.HasOne(m => m.Category)
                    .WithMany()
                    .HasForeignKey(m => m.CategoryId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(m => m.MedicineType)
                    .WithMany()
                    .HasForeignKey(m => m.MedicineTypeId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(m => m.Unit)
                    .WithMany()
                    .HasForeignKey(m => m.UnitId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(m => m.Generic)
                    .WithMany()
                    .HasForeignKey(m => m.GenericId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(m => m.Manufacturer)
                    .WithMany()
                    .HasForeignKey(m => m.ManufacturerId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<StockBatch>(entity =>
            {
                entity.Property(b => b.PurchasePrice).HasPrecision(18, 2);

                entity.HasIndex(b => new { b.MedicineId, b.BatchNumber })
                    .IsUnique();

                entity.HasIndex(b => b.ExpiryDate);

                entity.HasOne(b => b.Medicine)
                    .WithMany(m => m.Batches)
                    .HasForeignKey(b => b.MedicineId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.HasSequence<long>("invoice_seq")
                .StartsAt(1)
                .IncrementsBy(1);

            modelBuilder.Entity<PaymentMethod>()
                .HasIndex(x => x.Name)
                .IsUnique();

            modelBuilder.Entity<Sale>(entity =>
            {
                entity.Property(s => s.SubTotal).HasPrecision(18, 2);
                entity.Property(s => s.DiscountAmount).HasPrecision(18, 2);
                entity.Property(s => s.VatPercent).HasPrecision(5, 2);
                entity.Property(s => s.VatAmount).HasPrecision(18, 2);
                entity.Property(s => s.GrandTotal).HasPrecision(18, 2);
                entity.Property(s => s.AmountPaid).HasPrecision(18, 2);
                entity.Property(s => s.ChangeAmount).HasPrecision(18, 2);

                entity.HasIndex(s => s.InvoiceNumber).IsUnique();
                entity.HasIndex(s => s.SaleDate);

                entity.HasOne(s => s.PaymentMethod)
                    .WithMany()
                    .HasForeignKey(s => s.PaymentMethodId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<SaleItem>(entity =>
            {
                entity.Property(i => i.UnitPrice).HasPrecision(18, 2);
                entity.Property(i => i.LineTotal).HasPrecision(18, 2);

                entity.HasOne(i => i.Sale)
                    .WithMany(s => s.Items)
                    .HasForeignKey(i => i.SaleId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(i => i.Medicine)
                    .WithMany()
                    .HasForeignKey(i => i.MedicineId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<SaleItemBatch>(entity =>
            {
                entity.Property(b => b.PurchasePrice).HasPrecision(18, 2);

                entity.HasOne(b => b.SaleItem)
                    .WithMany(i => i.Batches)
                    .HasForeignKey(b => b.SaleItemId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(b => b.StockBatch)
                    .WithMany()
                    .HasForeignKey(b => b.StockBatchId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<StockMovement>(entity =>
            {
                entity.HasIndex(m => m.CreatedAt);
                entity.HasIndex(m => m.MedicineId);

                entity.HasOne(m => m.Medicine)
                    .WithMany()
                    .HasForeignKey(m => m.MedicineId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(m => m.StockBatch)
                    .WithMany()
                    .HasForeignKey(m => m.StockBatchId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}