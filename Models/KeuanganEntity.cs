using System.Text.Json;

namespace SiakadFinanceApi.Models;

public class KeuanganEntity
{
    public int Id { get; set; }
    public string MahasiswaExternalId { get; set; } = string.Empty;
    public decimal NilaiUkt { get; set; }
    public string StatusTagihan { get; set; } = "Belum Lunas";
    public decimal TotalDibayar { get; set; }
    public string RiwayatPembayaranJson { get; set; } = "[]";
    public DateTimeOffset LastSyncedAt { get; set; }
    public MahasiswaEntity? Mahasiswa { get; set; }

    public List<PembayaranDto> GetRiwayatPembayaran()
    {
        return JsonSerializer.Deserialize<List<PembayaranDto>>(RiwayatPembayaranJson) ?? [];
    }

    public void SetRiwayatPembayaran(IEnumerable<PembayaranDto> pembayaran)
    {
        RiwayatPembayaranJson = JsonSerializer.Serialize(pembayaran);
    }
}
