using Microsoft.EntityFrameworkCore;
using SiakadFinanceApi.Data;
using SiakadFinanceApi.Models;
using SiakadFinanceApi.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddSwaggerGen();
builder.Services.AddDbContext<AppDbContext>(options =>
{
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
        ?? "Data Source=siakad.db";

    options.UseSqlite(connectionString);
});

builder.Services.AddHttpClient<IMahasiswaApiService, MahasiswaApiService>(client =>
{
    client.BaseAddress = new Uri("https://mahasiswa-api-psi.vercel.app/");
});
builder.Services.AddScoped<IKeuanganSyncService, KeuanganSyncService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.MapGet("/", () => Results.Ok(new ApiResponse<object>(
    true,
    "API Keuangan SIAKAD is running",
    new
    {
        endpoints = new
        {
            sync = "POST /api/sync",
            syncStatus = "GET /api/sync/status",
            mahasiswa = "GET /api/mahasiswa",
            tambahMahasiswa = "POST /api/mahasiswa",
            keuangan = "GET /api/keuangan",
            pembayaran = "POST /api/keuangan/{mahasiswaId}/pembayaran"
        }
    })));

app.MapPost("/api/sync", async (IKeuanganSyncService service, CancellationToken cancellationToken) =>
{
    var result = await service.SyncAsync(cancellationToken);
    return Results.Ok(new ApiResponse<SyncResult>(true, "Sinkronisasi data mahasiswa dan keuangan berhasil", result));
});

app.MapGet("/api/sync/status", async (AppDbContext db, CancellationToken cancellationToken) =>
{
    var mahasiswaCount = await db.Mahasiswa.CountAsync(cancellationToken);
    var keuanganCount = await db.Keuangan.CountAsync(cancellationToken);
    var syncTimes = await db.Keuangan
        .Select(item => item.LastSyncedAt)
        .ToListAsync(cancellationToken);
    var lastSync = syncTimes.Count == 0 ? (DateTimeOffset?)null : syncTimes.Max();

    return Results.Ok(new ApiResponse<object>(true, "Status sinkronisasi", new
    {
        mahasiswaCount,
        keuanganCount,
        lastSync
    }));
});

app.MapGet("/api/mahasiswa", async (AppDbContext db, CancellationToken cancellationToken) =>
{
    var data = await db.Mahasiswa
        .OrderBy(item => item.Nama)
        .Select(item => MahasiswaDto.FromEntity(item))
        .ToListAsync(cancellationToken);

    return Results.Ok(new ApiResponse<List<MahasiswaDto>>(true, "Data mahasiswa tersinkronisasi", data));
});

app.MapPost("/api/mahasiswa", async (
    CreateMahasiswaRequest request,
    IMahasiswaApiService mahasiswaApiService,
    AppDbContext db,
    CancellationToken cancellationToken) =>
{
    if (string.IsNullOrWhiteSpace(request.Nama))
    {
        return Results.BadRequest(new ApiResponse<object>(false, "Nama mahasiswa wajib diisi", null));
    }

    if (string.IsNullOrWhiteSpace(request.ProgramStudi))
    {
        return Results.BadRequest(new ApiResponse<object>(false, "Program studi wajib diisi", null));
    }

    var now = DateTimeOffset.UtcNow;
    var apiMahasiswa = await mahasiswaApiService.CreateMahasiswaAsync(request, cancellationToken);
    var mataKuliah = apiMahasiswa.MataKuliah;
    var nilaiUkt = request.NilaiUkt ?? KeuanganSyncService.CalculateUkt(apiMahasiswa.ProgramStudi, mataKuliah.Count);
    var totalDibayar = request.TotalDibayar ?? 0;

    if (nilaiUkt <= 0)
    {
        return Results.BadRequest(new ApiResponse<object>(false, "Nilai UKT harus lebih dari 0", null));
    }

    if (totalDibayar < 0)
    {
        return Results.BadRequest(new ApiResponse<object>(false, "Total dibayar tidak boleh negatif", null));
    }

    var mahasiswa = new MahasiswaEntity
    {
        ExternalId = apiMahasiswa.Id,
        Nama = apiMahasiswa.Nama,
        ProgramStudi = apiMahasiswa.ProgramStudi,
        StatusAkademik = apiMahasiswa.StatusAkademik,
        CreatedAt = apiMahasiswa.CreatedAt == default ? now : apiMahasiswa.CreatedAt,
        LastSyncedAt = now
    };
    mahasiswa.SetMataKuliah(mataKuliah);

    var keuangan = new KeuanganEntity
    {
        MahasiswaExternalId = mahasiswa.ExternalId,
        NilaiUkt = nilaiUkt,
        TotalDibayar = totalDibayar,
        StatusTagihan = totalDibayar >= nilaiUkt ? "Lunas" : "Belum Lunas",
        LastSyncedAt = now,
        Mahasiswa = mahasiswa
    };

    if (totalDibayar > 0)
    {
        keuangan.SetRiwayatPembayaran([
            new PembayaranDto(now, totalDibayar, "Pembayaran awal input lokal")
        ]);
    }

    db.Mahasiswa.Add(mahasiswa);
    db.Keuangan.Add(keuangan);
    await db.SaveChangesAsync(cancellationToken);

    return Results.Created(
        $"/api/keuangan/{mahasiswa.ExternalId}",
        new ApiResponse<KeuanganDto>(true, "Mahasiswa berhasil ditambahkan ke API eksternal dan database keuangan lokal", KeuanganDto.FromEntity(keuangan)));
});

app.MapGet("/api/keuangan", async (AppDbContext db, CancellationToken cancellationToken) =>
{
    var data = await db.Keuangan
        .Include(item => item.Mahasiswa)
        .OrderBy(item => item.Mahasiswa!.Nama)
        .Select(item => KeuanganDto.FromEntity(item))
        .ToListAsync(cancellationToken);

    return Results.Ok(new ApiResponse<List<KeuanganDto>>(true, "Data keuangan mahasiswa", data));
});

app.MapGet("/api/keuangan/{mahasiswaId}", async (string mahasiswaId, AppDbContext db, CancellationToken cancellationToken) =>
{
    var data = await db.Keuangan
        .Include(item => item.Mahasiswa)
        .Where(item => item.MahasiswaExternalId == mahasiswaId)
        .Select(item => KeuanganDto.FromEntity(item))
        .FirstOrDefaultAsync(cancellationToken);

    return data is null
        ? Results.NotFound(new ApiResponse<object>(false, "Data keuangan mahasiswa tidak ditemukan", null))
        : Results.Ok(new ApiResponse<KeuanganDto>(true, "Detail keuangan mahasiswa", data));
});

app.MapPost("/api/keuangan/{mahasiswaId}/pembayaran", async (
    string mahasiswaId,
    CreatePembayaranRequest request,
    AppDbContext db,
    CancellationToken cancellationToken) =>
{
    if (request.Nominal <= 0)
    {
        return Results.BadRequest(new ApiResponse<object>(false, "Nominal pembayaran harus lebih dari 0", null));
    }

    var keuangan = await db.Keuangan
        .Include(item => item.Mahasiswa)
        .FirstOrDefaultAsync(item => item.MahasiswaExternalId == mahasiswaId, cancellationToken);

    if (keuangan is null)
    {
        return Results.NotFound(new ApiResponse<object>(false, "Data keuangan mahasiswa tidak ditemukan", null));
    }

    var pembayaran = keuangan.GetRiwayatPembayaran();
    pembayaran.Add(new PembayaranDto(
        DateTimeOffset.UtcNow,
        request.Nominal,
        string.IsNullOrWhiteSpace(request.Keterangan) ? "Pembayaran UKT" : request.Keterangan.Trim()));

    keuangan.TotalDibayar += request.Nominal;
    keuangan.StatusTagihan = keuangan.TotalDibayar >= keuangan.NilaiUkt ? "Lunas" : "Belum Lunas";
    keuangan.SetRiwayatPembayaran(pembayaran);

    await db.SaveChangesAsync(cancellationToken);

    return Results.Ok(new ApiResponse<KeuanganDto>(true, "Pembayaran berhasil disimpan", KeuanganDto.FromEntity(keuangan)));
});

app.Run();
