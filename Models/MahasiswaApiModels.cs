using System.Text.Json.Serialization;

namespace SiakadFinanceApi.Models;

public class MahasiswaApiResponse
{
    [JsonPropertyName("success")]
    public bool Success { get; set; }

    [JsonPropertyName("count")]
    public int Count { get; set; }

    [JsonPropertyName("data")]
    public List<MahasiswaApiItem> Data { get; set; } = [];
}

public class CreateMahasiswaApiResponse
{
    [JsonPropertyName("success")]
    public bool Success { get; set; }

    [JsonPropertyName("message")]
    public string Message { get; set; } = string.Empty;

    [JsonPropertyName("data")]
    public MahasiswaApiItem? Data { get; set; }
}

public class MahasiswaApiItem
{
    [JsonPropertyName("_id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("nama")]
    public string Nama { get; set; } = string.Empty;

    [JsonPropertyName("programStudi")]
    public string ProgramStudi { get; set; } = string.Empty;

    [JsonPropertyName("mataKuliah")]
    public List<string> MataKuliah { get; set; } = [];

    [JsonPropertyName("statusAkademik")]
    public string StatusAkademik { get; set; } = string.Empty;

    [JsonPropertyName("createdAt")]
    public DateTimeOffset CreatedAt { get; set; }
}
