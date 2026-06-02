using Microsoft.EntityFrameworkCore;
using SiakadFinanceApi.Data;
using SiakadFinanceApi.Models;

namespace SiakadFinanceApi.Services;

public interface IKeuanganSyncService
{
    Task<SyncResult> SyncAsync(CancellationToken cancellationToken);
}

public class KeuanganSyncService(
    AppDbContext db,
    IMahasiswaApiService mahasiswaApiService) : IKeuanganSyncService
{
    public async Task<SyncResult> SyncAsync(CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var apiMahasiswa = await mahasiswaApiService.GetMahasiswaAsync(cancellationToken);
        var inserted = 0;
        var updated = 0;

        foreach (var item in apiMahasiswa.Where(item => !string.IsNullOrWhiteSpace(item.Id)))
        {
            var mahasiswa = await db.Mahasiswa
                .Include(entity => entity.Keuangan)
                .FirstOrDefaultAsync(entity => entity.ExternalId == item.Id, cancellationToken);

            if (mahasiswa is null)
            {
                mahasiswa = new MahasiswaEntity { ExternalId = item.Id };
                db.Mahasiswa.Add(mahasiswa);
                inserted++;
            }
            else
            {
                updated++;
            }

            mahasiswa.Nama = item.Nama;
            mahasiswa.ProgramStudi = item.ProgramStudi;
            mahasiswa.StatusAkademik = item.StatusAkademik;
            mahasiswa.CreatedAt = item.CreatedAt;
            mahasiswa.LastSyncedAt = now;
            mahasiswa.SetMataKuliah(item.MataKuliah);

            mahasiswa.Keuangan ??= CreateKeuangan(item, now);
            mahasiswa.Keuangan.NilaiUkt = CalculateUkt(item.ProgramStudi, item.MataKuliah.Count);
            mahasiswa.Keuangan.StatusTagihan = mahasiswa.Keuangan.TotalDibayar >= mahasiswa.Keuangan.NilaiUkt
                ? "Lunas"
                : "Belum Lunas";
            mahasiswa.Keuangan.LastSyncedAt = now;
        }

        await db.SaveChangesAsync(cancellationToken);
        return new SyncResult(apiMahasiswa.Count, inserted, updated, now);
    }

    private static KeuanganEntity CreateKeuangan(MahasiswaApiItem mahasiswa, DateTimeOffset now)
    {
        var nilaiUkt = CalculateUkt(mahasiswa.ProgramStudi, mahasiswa.MataKuliah.Count);
        var totalDibayar = mahasiswa.StatusAkademik.Equals("Aktif", StringComparison.OrdinalIgnoreCase)
            ? nilaiUkt / 2
            : 0;

        var keuangan = new KeuanganEntity
        {
            MahasiswaExternalId = mahasiswa.Id,
            NilaiUkt = nilaiUkt,
            TotalDibayar = totalDibayar,
            StatusTagihan = totalDibayar >= nilaiUkt ? "Lunas" : "Belum Lunas",
            LastSyncedAt = now
        };

        if (totalDibayar > 0)
        {
            keuangan.SetRiwayatPembayaran([
                new PembayaranDto(now, totalDibayar, "Pembayaran awal otomatis dari API Keuangan")
            ]);
        }

        return keuangan;
    }

    public static decimal CalculateUkt(string programStudi, int jumlahMataKuliah)
    {
        var normalized = programStudi.ToLowerInvariant();
        var baseUkt = normalized switch
        {
            var value when value.Contains("informatika") => 7_500_000m,
            var value when value.Contains("teknologi informasi") => 7_000_000m,
            var value when value.Contains("teknik") => 6_500_000m,
            _ => 5_000_000m
        };

        return baseUkt + Math.Max(1, jumlahMataKuliah) * 250_000m;
    }
}
