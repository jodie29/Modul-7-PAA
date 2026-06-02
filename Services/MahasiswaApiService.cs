using SiakadFinanceApi.Models;

namespace SiakadFinanceApi.Services;

public interface IMahasiswaApiService
{
    Task<List<MahasiswaApiItem>> GetMahasiswaAsync(CancellationToken cancellationToken);
    Task<MahasiswaApiItem> CreateMahasiswaAsync(CreateMahasiswaRequest request, CancellationToken cancellationToken);
}

public class MahasiswaApiService(HttpClient httpClient) : IMahasiswaApiService
{
    public async Task<List<MahasiswaApiItem>> GetMahasiswaAsync(CancellationToken cancellationToken)
    {
        var response = await httpClient.GetFromJsonAsync<MahasiswaApiResponse>("api/mahasiswa", cancellationToken);

        if (response is null || !response.Success)
        {
            throw new InvalidOperationException("API Mahasiswa tidak mengembalikan data yang valid.");
        }

        return response.Data;
    }

    public async Task<MahasiswaApiItem> CreateMahasiswaAsync(CreateMahasiswaRequest request, CancellationToken cancellationToken)
    {
        var payload = new
        {
            nama = request.Nama.Trim(),
            programStudi = request.ProgramStudi.Trim(),
            mataKuliah = request.MataKuliah
                .Where(item => !string.IsNullOrWhiteSpace(item))
                .Select(item => item.Trim())
                .ToList(),
            statusAkademik = string.IsNullOrWhiteSpace(request.StatusAkademik)
                ? "Aktif"
                : request.StatusAkademik.Trim()
        };

        var httpResponse = await httpClient.PostAsJsonAsync("api/mahasiswa", payload, cancellationToken);
        var response = await httpResponse.Content.ReadFromJsonAsync<CreateMahasiswaApiResponse>(cancellationToken);

        if (!httpResponse.IsSuccessStatusCode || response is null || !response.Success || response.Data is null)
        {
            throw new InvalidOperationException("Gagal menambahkan data mahasiswa ke API Mahasiswa eksternal.");
        }

        return response.Data;
    }
}
