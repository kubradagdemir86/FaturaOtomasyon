# Fatura ve Belge İşleme Otomasyonu

Gelen faturaları (PDF, JPG, PNG) okuyan, OCR ve yapay zekâ ile bilgilerini çıkaran, kullanıcı onayından sonra
veritabanına kaydeden ve raporlayan Windows masaüstü uygulaması. Üniversite dönem projesi.

![Özet ekranı](docs/ekranlar/ozet.png)

**[Proje raporu (PDF)](docs/Donem_Projesi_Raporu_230541035.pdf)**

## Neler yapar?

- **Belgeden fatura ekleme:** PDF metnini doğrudan, taranmış belgeleri OCR ile okur; Gemini ile firma, fatura no,
  tarihler, tutarlar, kategori ve kalemleri ayırır.
- **Kontrol ve onay:** Belge solda, okunan bilgiler sağda gösterilir. Kullanıcı onaylamadan hiçbir şey kaydedilmez.
- **Doğrulama:** Eksik bilgi, tutar tutarsızlığı, KDV oranı, tarih, vergi numarası ve mükerrer fatura kontrolleri.
- **Yönetim:** Fatura ve firma ekleme, düzenleme, silme; arama, filtreleme, Excel'e aktarma.
- **Raporlar:** Günlük ve aylık rapor; önizleme, yazdırma, PDF ve Excel.
- **Özet ekranı:** Aylık, kategori ve firma grafikleri; vadesi yaklaşan ve geçen ödemeler.

| Kontrol ve kaydetme | Raporlar |
|---|---|
| ![Kontrol ekranı](docs/ekranlar/kontrol-ve-kaydet.png) | ![Raporlar](docs/ekranlar/raporlar.png) |
| **Fatura listesi** | **Belge okuma** |
| ![Fatura listesi](docs/ekranlar/fatura-listesi.png) | ![Belge okuma](docs/ekranlar/belge-okuma.png) |

## Belge nasıl işlenir?

```mermaid
flowchart LR
    A[PDF / JPG / PNG] --> B{PDF içinde<br/>metin var mı?}
    B -- Evet --> D[Ham metin]
    B -- Hayır --> C[Tesseract OCR] --> D
    D --> E[Gemini<br/>JSON şemasıyla]
    E -. ulaşılamazsa .-> F[Kural tabanlı yedek]
    E --> G[Metinle karşılaştırma]
    F --> G
    G --> H[Kullanıcı kontrolü] --> I[(SQL Server)]
```

Yapay zekânın verdiği fatura numarası, vergi numarası ve tutarlar belge metninde aranır; metinde geçmeyen ya da
düşük güvenli değerler ekranda işaretlenir.

## Katmanlar

| Proje | Görev |
|---|---|
| `FaturaOtomasyon.UI` | DevExpress formları, grafikler ve XtraReports raporları |
| `FaturaOtomasyon.Business` | İş kuralları, doğrulama, OCR, yapay zekâ, rapor hesapları |
| `FaturaOtomasyon.DataAccess` | DbContext, EF Core ayarları, migration ve repository'ler |
| `FaturaOtomasyon.Entities` | Varlık sınıfları, enum'lar, DTO'lar |

Bağımlılık yönü: `UI → Business → DataAccess → Entities`

### Veritabanı

```mermaid
erDiagram
    Firmalar ||--o{ Faturalar : keser
    Kategoriler |o--o{ Faturalar : gruplar
    Faturalar ||--o{ FaturaKalemleri : icerir
    Faturalar ||--o{ DogrulamaUyarilari : tasir
    Faturalar |o--o| Belgeler : dayanir
    Belgeler ||--o{ YapayZekaAnalizleri : analiz_edilir
```

### Nesne yönelimli programlama örnekleri

| Kavram | Nerede? |
|---|---|
| Kapsülleme | `Fatura.Durum` yalnızca `Onayla()`, `IptalEt()` gibi metotlarla değişir |
| Kalıtım | `BaseEntity`, `BaseForm`, `RaporSablonu → GunlukRapor / AylikRapor` |
| Çok biçimlilik | `IDogrulamaKurali` (7 kural), `IMetinCikarici` (3 yöntem), `IFaturaAlanCikarici` (Gemini / yedek) |
| Generics | `IRepository<T>` |
| Hata yönetimi | `FaturaOtomasyonException` ve türeyen sınıflar |

## Teknolojiler

C# / .NET 10, Windows Forms, DevExpress 26.1 (XtraGrid, XtraCharts, XtraReports), SQL Server, Entity Framework Core 10
(Code-First), Tesseract OCR, PdfPig, PDFtoImage, Google Gemini API.

## Kurulum

1. **Visual Studio 2026** (.NET desktop development), **DevExpress 26.1** ve **SQL Server** kurulu olmalı.
2. `src/FaturaOtomasyon.UI` klasöründeki `appsettings.Local.ornek.json` dosyasını `appsettings.Local.json` adıyla kopyalayın ve
   `FaturaDb` alanına kendi SQL Server bağlantı cümlenizi yazın
   ([yazım kuralları](https://learn.microsoft.com/ef/core/miscellaneous/connection-strings)). Bu dosya `.gitignore` içindedir.
   Veritabanı ve tablolar ilk açılışta kendiliğinden oluşur.
3. [Google AI Studio](https://aistudio.google.com/apikey) üzerinden bir Gemini anahtarı alın ve PowerShell'de kaydedin
   (anahtar olmadan da uygulama yedek yöntemle çalışır):

   ```powershell
   [Environment]::SetEnvironmentVariable('GEMINI_API_KEY', [Net.NetworkCredential]::new('', (Read-Host 'Gemini anahtari' -AsSecureString)).Password.Trim(), 'User')
   ```

4. **Uygulamayı Başlat.cmd** dosyasına çift tıklayın ya da `FaturaOtomasyon.slnx` dosyasını Visual Studio'da açıp F5'e basın.

Denemek için: menüden **Örnek Veriler → Örnek Verileri Yükle** ve `ornek-belgeler` klasöründeki uydurma faturalar.

## Güvenlik ve gizlilik

- API anahtarı koda, ayar dosyasına ya da repoya yazılmaz; Windows kullanıcı ortam değişkeninden okunur.
- Bağlantı cümlesi repoya gönderilmez; yalnızca yerel `appsettings.Local.json` dosyasında durur.
- Belge metni analiz için Google Gemini'ye gönderilir. Ücretsiz katmanda Google bu verileri ürünlerini geliştirmek için
  kullanabilir; gerçek faturalarla kullanmadan önce bunu göz önünde bulundurun.
- Onaylanan belgeler `Belgelerim\FaturaOtomasyon\Belgeler` klasöründe saklanır.

## Bilinen sınırlar

- Taranmış PDF'lerde ilk 5 sayfa okunur; dosya boyutu en fazla 20 MB.
- Yedek yöntem fatura kalemlerini çıkarmaz.
- DevExpress deneme lisansıyla üretilen raporların altında "For evaluation purposes only" yazısı bulunur.
