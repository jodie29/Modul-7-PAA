using Microsoft.EntityFrameworkCore;
using SiakadFinanceApi.Models;

namespace SiakadFinanceApi.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<MahasiswaEntity> Mahasiswa => Set<MahasiswaEntity>();
    public DbSet<KeuanganEntity> Keuangan => Set<KeuanganEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<MahasiswaEntity>(entity =>
        {
            entity.HasKey(item => item.Id);
            entity.HasIndex(item => item.ExternalId).IsUnique();
            entity.Property(item => item.ExternalId).HasMaxLength(64);
            entity.Property(item => item.Nama).HasMaxLength(150);
            entity.Property(item => item.ProgramStudi).HasMaxLength(150);
            entity.Property(item => item.StatusAkademik).HasMaxLength(50);
        });

        modelBuilder.Entity<KeuanganEntity>(entity =>
        {
            entity.HasKey(item => item.Id);
            entity.HasIndex(item => item.MahasiswaExternalId).IsUnique();
            entity.Property(item => item.MahasiswaExternalId).HasMaxLength(64);
            entity.Property(item => item.StatusTagihan).HasMaxLength(50);
            entity.HasOne(item => item.Mahasiswa)
                .WithOne(item => item.Keuangan)
                .HasForeignKey<KeuanganEntity>(item => item.MahasiswaExternalId)
                .HasPrincipalKey<MahasiswaEntity>(item => item.ExternalId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
