namespace SiakadFinanceApi.Models;

public record MahasiswaDto(
    string Id,
    string Nama,
    string ProgramStudi,
    List<string> MataKuliah,
    string StatusAkademik,
    DateTimeOffset CreatedAt)
{
    public static MahasiswaDto FromEntity(MahasiswaEntity entity)
    {
        return new MahasiswaDto(
            entity.ExternalId,
            entity.Nama,
            entity.ProgramStudi,
            entity.GetMataKuliah(),
            entity.StatusAkademik,
            entity.CreatedAt);
    }
}

public record PembayaranDto(DateTimeOffset Tanggal, decimal Nominal, string Keterangan);

public record KeuanganDto(
    string MahasiswaId,
    string Nama,
    string ProgramStudi,
    List<string> MataKuliah,
    string StatusAkademik,
    decimal NilaiUkt,
    decimal TotalDibayar,
    decimal SisaTagihan,
    string StatusTagihan,
    List<PembayaranDto> RiwayatPembayaran,
    DateTimeOffset LastSyncedAt)
{
    public static KeuanganDto FromEntity(KeuanganEntity entity)
    {
        var mahasiswa = entity.Mahasiswa ?? new MahasiswaEntity { ExternalId = entity.MahasiswaExternalId };

        return new KeuanganDto(
            entity.MahasiswaExternalId,
            mahasiswa.Nama,
            mahasiswa.ProgramStudi,
            mahasiswa.GetMataKuliah(),
            mahasiswa.StatusAkademik,
            entity.NilaiUkt,
            entity.TotalDibayar,
            Math.Max(0, entity.NilaiUkt - entity.TotalDibayar),
            entity.StatusTagihan,
            entity.GetRiwayatPembayaran(),
            entity.LastSyncedAt);
    }
}

public record CreatePembayaranRequest(decimal Nominal, string? Keterangan);

public record CreateMahasiswaRequest(
    string Nama,
    string ProgramStudi,
    List<string> MataKuliah,
    string StatusAkademik,
    decimal? NilaiUkt,
    decimal? TotalDibayar);

public record SyncResult(int JumlahApiMahasiswa, int Inserted, int Updated, DateTimeOffset SyncedAt);
