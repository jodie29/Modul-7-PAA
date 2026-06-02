using System.Text.Json;

namespace SiakadFinanceApi.Models;

public class MahasiswaEntity
{
    public int Id { get; set; }
    public string ExternalId { get; set; } = string.Empty;
    public string Nama { get; set; } = string.Empty;
    public string ProgramStudi { get; set; } = string.Empty;
    public string MataKuliahJson { get; set; } = "[]";
    public string StatusAkademik { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset LastSyncedAt { get; set; }
    public KeuanganEntity? Keuangan { get; set; }

    public List<string> GetMataKuliah()
    {
        return JsonSerializer.Deserialize<List<string>>(MataKuliahJson) ?? [];
    }

    public void SetMataKuliah(IEnumerable<string> mataKuliah)
    {
        MataKuliahJson = JsonSerializer.Serialize(mataKuliah);
    }
}
