# Fatura ve Belge İşleme Otomasyonu

İşletmelere gelen faturaları (PDF, JPG, PNG) okuyan, OCR ve yapay zekâ ile bilgilerini çıkaran,
kullanıcı onayından sonra veritabanına kaydeden ve raporlayan Windows masaüstü uygulaması.

## Teknolojiler

- C# / .NET 10, Windows Forms
- DevExpress WinForms 26.1 (arayüz ve XtraReports)
- SQL Server + Entity Framework Core (Code-First)
- Tesseract OCR, PdfPig
- Google Gemini API

## Katmanlar

| Proje | Görev |
|---|---|
| `FaturaOtomasyon.Entities` | Varlık sınıfları, enum'lar, DTO'lar |
| `FaturaOtomasyon.DataAccess` | DbContext, EF Core ayarları, repository'ler |
| `FaturaOtomasyon.Business` | İş kuralları, doğrulama, OCR, yapay zekâ, raporlar |
| `FaturaOtomasyon.UI` | DevExpress formları ve raporları |

Bağımlılık yönü: `UI → Business → DataAccess → Entities`

## Kurulum

1. Visual Studio 2026 (.NET desktop development) ve DevExpress 26.1 kurulu olmalı.
2. `src/FaturaOtomasyon.UI/appsettings.json` içindeki `FaturaDb` bağlantı cümlesini kendi SQL Server adınıza göre düzenleyin.
3. Gemini API anahtarı kaynak koda yazılmaz. Kurulum adımı ilgili aşamada eklenecek.

## Güvenlik

API anahtarları ve kişisel bilgiler repoya eklenmez. Bağlantı cümlesi Windows kimlik doğrulaması kullandığı için şifre içermez.
