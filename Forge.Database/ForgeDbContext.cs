using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Forge.Database.Models;
using Forge.Database.SoftDelete;

namespace Forge.Database
{
    public class ForgeDbContext : DbContext
    {
        public ForgeDbContext()
        {

        }

        public ForgeDbContext(DbContextOptions<ForgeDbContext> options) : base(options)
        {

        }

        public DbSet<User> Users { get; set; }
        public DbSet<Role> Roles { get; set; }
        public DbSet<Claim> Claims { get; set; }
        public DbSet<WorkStation> WorkStations{ get; set; }
        public DbSet<OperationType> OperationTypes { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<Unit> Units { get; set; }
        public DbSet<Contractor> Contractors { get; set; }
        public DbSet<Technology> Technologies { get; set; }
        public DbSet<OperationTechnology> OperationTechnologies { get; set; }
        public DbSet<OperationTechnologyProduct> OperationTechnologyInputs { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<User>()
                .HasIndex(u => u.Login)
                .IsUnique()
                .HasFilter("IsDeleted = 0");

            modelBuilder.Entity<Role>()
                .HasIndex(r => r.Name)
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");

            modelBuilder.Entity<User>()
                .HasMany(a => a.Roles)
                .WithMany(a => a.Users);

            modelBuilder.Entity<Role>()
                .HasMany(a => a.Claims)
                .WithMany(a => a.Roles);

            modelBuilder.Entity<Claim>()
                .HasIndex(c => c.Key)
                .IsUnique();

            modelBuilder.Entity<WorkStation>()
                .HasIndex(r => r.Name)
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");

            modelBuilder.Entity<WorkStation>()
                .HasIndex(r => r.Code)
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");

            modelBuilder.Entity<OperationType>()
                .HasIndex(r => r.Name)
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");

            modelBuilder.Entity<WorkStation>()
                .HasMany(a => a.OperationTypes)
                .WithMany(a => a.WorkStations);

            modelBuilder.Entity<Product>()
                .HasIndex(a => a.Name)
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");

            modelBuilder.Entity<Product>()
                .HasIndex(a => a.Code)
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");

            modelBuilder.Entity<Unit>()
                .HasIndex(a => a.Name)
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");

            modelBuilder.Entity<Unit>()
                .HasIndex(a => a.Code)
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");

            modelBuilder.Entity<Product>()
                .HasOne(a => a.Unit)
                .WithMany(a => a.Products)
                .HasForeignKey(a => a.UnitId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Contractor>()
                .HasIndex(a => a.Name)
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");

            modelBuilder.Entity<Contractor>()
                .HasIndex(a => a.Code)
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");

            modelBuilder.Entity<Technology>()
                .HasIndex(a => a.Name)
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");

            // 1:n — technologia ma jeden produkt, produkt może być wytwarzany przez wiele technologii.
            // Restrict, żeby usunięcie produktu nie kasowało technologii.
            modelBuilder.Entity<Technology>()
                .HasOne(a => a.Product)
                .WithMany()
                .HasForeignKey(a => a.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Technology>()
                .HasMany(a => a.Operations)
                .WithOne(a => a.Technology)
                .HasForeignKey(a => a.TechnologyId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<OperationTechnology>()
                .HasOne(a => a.OperationType)
                .WithMany(a => a.OperationTechnologies)
                .HasForeignKey(a => a.OperationTypeId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<OperationTechnology>()
                .HasMany(a => a.WorkStations)
                .WithMany(a => a.OperationTechnologies);

            modelBuilder.Entity<OperationTechnology>()
                .HasMany(a => a.PreviousOperations)
                .WithMany(a => a.NextOperations)
                .UsingEntity(j => j.ToTable("OperationTechnologyDependencies"));
            
            modelBuilder.Entity<OperationTechnology>()
                .HasMany(a => a.OperationProducts)
                .WithOne(a => a.OperationTechnology)
                .HasForeignKey(a => a.OperationTechnologyId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<OperationTechnologyProduct>()
                .HasOne(a => a.Product)
                .WithMany(a => a.OperationTechnologyProducts)
                .HasForeignKey(a => a.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<OperationTechnologyProduct>()
                .HasIndex(a => new { a.OperationTechnologyId, a.ProductId })
                .IsUnique();

            modelBuilder.Entity<OperationTechnology>()
                .Property(a => a.ProductionRate)
                .HasPrecision(18, 2);

            modelBuilder.Entity<OperationTechnology>()
                .Property(a => a.PlannedUnitTimeSeconds)
                .HasPrecision(18, 2);

            modelBuilder.Entity<OperationTechnologyProduct>()
                .Property(a => a.Quantity)
                .HasPrecision(18, 2);

            ApplySoftDeleteFilter(modelBuilder);
        }

        private static void ApplySoftDeleteFilter(ModelBuilder modelBuilder)
        {
            foreach (var entityType in modelBuilder.Model.GetEntityTypes())
            {
                if (!typeof(ISoftDeletable).IsAssignableFrom(entityType.ClrType))
                {
                    continue;
                }

                var parameter = Expression.Parameter(entityType.ClrType, "e");
                var property = Expression.Property(parameter, nameof(ISoftDeletable.IsDeleted));
                var notDeleted = Expression.Not(property);
                var lambda = Expression.Lambda(notDeleted, parameter);

                modelBuilder.Entity(entityType.ClrType).HasQueryFilter(lambda);
            }
        }
    }
}
