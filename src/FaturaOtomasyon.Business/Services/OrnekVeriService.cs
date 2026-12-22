using FaturaOtomasyon.Business.Exceptions;
using FaturaOtomasyon.DataAccess.Repositories.Abstract;
using FaturaOtomasyon.Entities.Entities;

namespace FaturaOtomasyon.Business.Services;

/// <summary>
/// Sunum ve deneme için uydurma faturalar ekler. Eklenen her kayıt işaretlidir; silme işlemi yalnızca
/// işaretli kayıtları siler, kullanıcının kendi faturalarına dokunmaz.
/// </summary>
public class OrnekVeriService : IOrnekVeriService
{
    private const string Isaret = "Örnek veri (uydurma)";
    private const string NoOnEki = "ORN";

    private readonly IFaturaRepository _faturaRepository;
    private readonly IFirmaRepository _firmaRepository;
    private readonly IKategoriRepository _kategoriRepository;
    private readonly IFaturaService _faturaService;

    public OrnekVeriService(IFaturaRepository faturaRepository, IFirmaRepository firmaRepository,
        IKategoriRepository kategoriRepository, IFaturaService faturaService)
    {
        _faturaRepository = faturaRepository;
        _firmaRepository = firmaRepository;
        _kategoriRepository = kategoriRepository;
        _faturaService = faturaService;
    }

    // Firma, kategori, ayın kaçında kesildiği, ortalama tutar, KDV oranı
    private static readonly (string Firma, string Kategori, int Gun, decimal Tutar, decimal Kdv)[] Sablonlar =
    {
        ("Örnek Kiralama A.Ş.", "Kira", 1, 18000m, 20),
        ("Örnek Elektrik Perakende A.Ş.", "Elektrik", 4, 2100m, 20),
        ("Örnek Bulut Yazılım Ltd. Şti.", "Yazılım ve Lisans", 7, 4500m, 20),
        ("Örnek Telekom A.Ş.", "İletişim", 10, 750m, 20),
        ("Örnek Kargo Lojistik A.Ş.", "Ulaşım ve Yakıt", 13, 1300m, 20),
        ("Örnek Ofis Malzemeleri Ltd. Şti.", "Kırtasiye ve Ofis", 16, 2600m, 10),
        ("Örnek Yemek Hizmetleri Ltd. Şti.", "Yiyecek ve İçecek", 19, 5200m, 10),
    };

    public async Task<int> YukleAsync()
    {
        if ((await OrnekFaturalarAsync()).Count > 0)
            throw new IsKuraliException("Örnek veriler zaten yüklü. Yeniden yüklemek için önce silin.");

        var kategoriler = (await _kategoriRepository.TumunuGetirAsync()).ToDictionary(k => k.Ad, k => k.Id);
        var firmalar = (await _firmaRepository.BulAsync(f => f.Adres == Isaret)).ToDictionary(f => f.Unvan);
        var rastgele = new Random(2026);   // Sabit tohum: her yüklemede aynı tutarlar çıkar
        var bugun = DateTime.Today;
        var buAy = new DateTime(bugun.Year, bugun.Month, 1);
        int sira = 0;

        for (int geri = 7; geri >= 0; geri--)
        {
            foreach (var s in Sablonlar)
            {
                var tarih = buAy.AddMonths(-geri).AddDays(s.Gun - 1);
                var ara = Math.Round(s.Tutar * (0.8m + (decimal)rastgele.NextDouble() * 0.4m), 2);
                if (tarih > bugun) continue;   // Gelecek tarihli fatura olamaz

                if (!firmalar.TryGetValue(s.Firma, out var firma))
                {
                    firma = new Firma { Unvan = s.Firma, Adres = Isaret };
                    firmalar[s.Firma] = firma;
                }
                sira++;
                var kdv = Math.Round(ara * s.Kdv / 100, 2);
                var fatura = new Fatura
                {
                    FirmaId = firma.Id, Firma = firma,
                    KategoriId = kategoriler.TryGetValue(s.Kategori, out var k) ? k : null,
                    FaturaNo = $"{NoOnEki}{tarih.Year}{sira:D9}",
                    FaturaTarihi = tarih, SonOdemeTarihi = tarih.AddDays(20),
                    AraToplam = ara, KdvTutari = kdv, GenelToplam = ara + kdv, Notlar = Isaret
                };

                // İletişim faturalarında ÖİV olur: "tutarsızlık uyarısı" örneği (yalnızca son iki ay).
                if (s.Kategori == "İletişim" && geri < 2) fatura.GenelToplam += Math.Round(ara * 0.10m, 2);
                // Geçen ayki yazılım faturası dövizli: para birimlerinin ayrı toplandığı görülsün.
                if (s.Kategori == "Yazılım ve Lisans" && geri == 1) fatura.ParaBirimi = "USD";

                await _faturaService.KaydetAsync(fatura);

                if (s.Kategori == "Kırtasiye ve Ofis" && geri == 3) await _faturaService.IptalEtAsync(fatura.Id);
                else if (geri > 1 || (geri == 1 && s.Gun < 10)) await _faturaService.OdendiIsaretleAsync(fatura.Id);
            }
        }
        return sira;
    }

    public async Task<int> SilAsync()
    {
        var faturalar = await OrnekFaturalarAsync();
        foreach (var f in faturalar) _faturaRepository.Sil(f);
        await _faturaRepository.KaydetAsync();

        // Kullanıcı örnek firmaya kendi faturasını eklediyse o firma kalır.
        foreach (var firma in await _firmaRepository.BulAsync(f => f.Adres == Isaret))
            if (!await _firmaRepository.FaturasiVarMiAsync(firma.Id))
                _firmaRepository.Sil(firma);
        await _firmaRepository.KaydetAsync();
        return faturalar.Count;
    }

    // Belgesi olan fatura örnek değildir; kullanıcı düzenleyip sahiplendiyse (notu değiştiyse) de silinmez.
    private Task<List<Fatura>> OrnekFaturalarAsync() =>
        _faturaRepository.BulAsync(f => f.FaturaNo.StartsWith(NoOnEki) && f.Notlar == Isaret && f.Belge == null);
}
