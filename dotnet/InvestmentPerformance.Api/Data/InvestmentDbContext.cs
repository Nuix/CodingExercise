using InvestmentPerformance.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace InvestmentPerformance.Api.Data;

public class InvestmentDbContext(DbContextOptions<InvestmentDbContext> options) : DbContext(options)
{
    public DbSet<Investment> Investments => Set<Investment>();
    public DbSet<Purchase> Purchases => Set<Purchase>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Investment>(entity =>
        {
            entity.ToTable("investment");
            entity.HasKey(i => i.Id);
            entity.Property(i => i.Id).ValueGeneratedNever();
            entity.Property(i => i.Name).HasMaxLength(200).IsRequired();
            entity.Property(i => i.Symbol).HasMaxLength(20).IsRequired();
            entity.Property(i => i.AssetType).HasConversion<string>().HasMaxLength(20);
            entity.HasIndex(i => i.UserId);
            entity.HasMany(i => i.Purchases).WithOne().HasForeignKey(p => p.InvestmentId);
        });

        modelBuilder.Entity<Purchase>(entity =>
        {
            entity.ToTable("purchase");
            entity.HasKey(p => p.Id);
            entity.HasIndex(p => p.InvestmentId);
        });
    }
}
