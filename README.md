# SiakadFinanceApi

API Keuangan SIAKAD untuk tugas sinkronisasi API. Aplikasi ini mengambil data mahasiswa secara dinamis dari:

```text
https://mahasiswa-api-psi.vercel.app/api/mahasiswa
```

Data mahasiswa disimpan ke tabel `Mahasiswa`, sedangkan data keuangan disimpan ke tabel `Keuangan` pada database SQLite `siakad.db`.

## Menjalankan API

```bash
dotnet run --urls http://localhost:5019
```

## Endpoint

```http
GET /
```

Mengecek API berjalan.

```http
POST /api/sync
```

Mengambil data API Mahasiswa, lalu melakukan insert atau update ke database lokal.

```http
GET /api/sync/status
```

Melihat jumlah data yang sudah tersinkronisasi.

```http
GET /api/mahasiswa
```

Melihat data mahasiswa hasil sinkronisasi.

```http
POST /api/mahasiswa
Content-Type: application/json

{
  "nama": "Budi Santoso",
  "programStudi": "Teknologi Informasi",
  "mataKuliah": ["PAA", "Pemrograman Web"],
  "statusAkademik": "Aktif",
  "nilaiUkt": null,
  "totalDibayar": 1000000
}
```

Menambahkan mahasiswa ke API Mahasiswa eksternal sekaligus menyimpan data keuangan ke database lokal. `nilaiUkt` boleh `null`; jika kosong, sistem menghitung UKT otomatis dari program studi dan jumlah mata kuliah.

```http
GET /api/keuangan
```

Melihat data keuangan beserta data mahasiswa terkait.

```http
GET /api/keuangan/{mahasiswaId}
```

Melihat detail keuangan satu mahasiswa berdasarkan `_id` dari API Mahasiswa.

```http
POST /api/keuangan/{mahasiswaId}/pembayaran
Content-Type: application/json

{
  "nominal": 1000000,
  "keterangan": "Cicilan UKT"
}
```

Menambahkan riwayat pembayaran dan memperbarui status tagihan.

## Verifikasi

Hasil uji lokal:

```text
dotnet build: berhasil, 0 warning, 0 error
POST /api/sync: 34 data mahasiswa berhasil disinkronkan
GET /api/keuangan: 34 data keuangan tersedia
```
