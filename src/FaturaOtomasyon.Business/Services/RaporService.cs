using FaturaOtomasyon.DataAccess.Repositories.Abstract;
using FaturaOtomasyon.Entities.DTOs;
using FaturaOtomasyon.Entities.Entities;
using FaturaOtomasyon.Entities.Enums;

namespace FaturaOtomasyon.Business.Services;

/// <summary>
/// Rapor ve özet ekranı hesapları. Ortak kurallar:
///  - Fatura, FATURA TARİHİNE göre döneme girer (sisteme eklendiği tarihe göre değil).
///  - İptal edilen faturalar listelenir ama hiçbir toplama katılmaz.
///  - Farklı para birimleri toplanmaz; dağılım ve grafikler yalnızca TL faturaları kapsar.
/// </summary>
public class RaporService : IRaporService
{
    private const string Tl = "TRY";
    private readonly IFaturaRepository _faturaRepository;

    public RaporService(IFaturaRepository faturaRepository) => _faturaRepository = faturaRepository;

    public async Task<FaturaRaporu> GunlukAsync(DateTime gun) =>
        Olustur(await GetirAsync(gun.Date, gun.Date), gun.Date, gun.Date, null);

    public async Task<FaturaRaporu> AylikAsync(int yil, int ay)
    {
        var ilkGun = new DateTime(yil, ay, 1);
        var sonGun = ilkGun.AddMonths(1).AddDays(-1);
        var onceki = await GetirAsync(ilkGun.AddMonths(-1), ilkGun.AddDays(-1));
        return Olustur(await GetirAsync(ilkGun, sonGun), ilkGun, sonGun, Topla(onceki, Tl).GenelToplam);
    }

    public async Task<OzetVerisi> OzetAsync(int aySayisi = 12)
    {
        var tumu = await _faturaRepository.FiltreleAsync(new FaturaFiltresi());
        var gecerli = tumu.Where(f => f.Durum != FaturaDurumu.Iptal).ToList();
        var tl = gecerli.Where(f => f.ParaBirimi == Tl).ToList();

        var buAy = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        var ilkAy = buAy.AddMonths(1 - aySayisi);
        var donem = tl.Where(f => f.FaturaTarihi >= ilkAy && f.FaturaTarihi < buAy.AddMonths(1)).ToList();

        return new OzetVerisi
        {
            BuAy = Topla(donem.Where(f => f.FaturaTarihi >= buAy), Tl),
            TumZamanlar = Topla(tl, Tl),
            VadesiGecenAdet = tl.Count(VadesiGectiMi),
            KontrolGerekenAdet = gecerli.Count(f => f.Uyarilar.Any(u => !u.CozulduMu)),
            // Faturası olmayan aylar da 0 olarak yer alır; grafikte ay atlanmaz.
            Aylar = Enumerable.Range(0, aySayisi).Select(i => ilkAy.AddMonths(i)).Select(ay =>
            {
                var aydakiler = donem.Where(f => f.FaturaTarihi.Year == ay.Year && f.FaturaTarihi.Month == ay.Month).ToList();
                return new AylikToplam(ay, aydakiler.Count, aydakiler.Sum(f => f.GenelToplam));
            }).ToList(),
            Kategoriler = Dagit(donem, KategoriAdi, 6),
            Firmalar = Dagit(donem, f => f.Firma.Unvan, 6),
            OdemeBekleyenler = gecerli
                .Where(f => f.Durum != FaturaDurumu.Odendi && f.SonOdemeTarihi is not null)
                .OrderBy(f => f.SonOdemeTarihi).Select(Satir).ToList()
        };
    }

    private Task<List<Fatura>> GetirAsync(DateTime baslangic, DateTime bitis) =>
        _faturaRepository.FiltreleAsync(new FaturaFiltresi { BaslangicTarihi = baslangic, BitisTarihi = bitis });

    private static FaturaRaporu Olustur(List<Fatura> faturalar, DateTime baslangic, DateTime bitis, decimal? onceki)
    {
        var gecerli = faturalar.Where(f => f.Durum != FaturaDurumu.Iptal).ToList();
        var tl = gecerli.Where(f => f.ParaBirimi == Tl).ToList();

        return new FaturaRaporu
        {
            Baslangic = baslangic,
            Bitis = bitis,
            Faturalar = faturalar.OrderBy(f => f.FaturaTarihi).ThenBy(f => f.FaturaNo).Select(Satir).ToList(),
            // TL satırı her zaman vardır (0 olsa da); diğer para birimleri yalnızca kullanıldıysa eklenir.
            Toplamlar = gecerli.Select(f => f.ParaBirimi).Where(p => p != Tl).Distinct().Order().Prepend(Tl)
                .Select(p => Topla(gecerli, p)).ToList(),
            Kategoriler = Dagit(tl, KategoriAdi),
            Firmalar = Dagit(tl, f => f.Firma.Unvan, 10),
            Uyarilar = gecerli.SelectMany(f => f.Uyarilar.Where(u => !u.CozulduMu)
                .Select(u => new RaporUyarisi(f.FaturaNo, f.Firma.Unvan, u.Mesaj))).ToList(),
            IptalSayisi = faturalar.Count - gecerli.Count,
            OncekiDonemToplami = onceki
        };
    }

    private static ParaBirimiToplami Topla(IEnumerable<Fatura> faturalar, string paraBirimi)
    {
        var f = faturalar.Where(x => x.ParaBirimi == paraBirimi && x.Durum != FaturaDurumu.Iptal).ToList();
        return new ParaBirimiToplami
        {
            ParaBirimi = paraBirimi,
            Adet = f.Count,
            AraToplam = f.Sum(x => x.AraToplam),
            Kdv = f.Sum(x => x.KdvTutari),
            GenelToplam = f.Sum(x => x.GenelToplam),
            Odenen = f.Where(x => x.Durum == FaturaDurumu.Odendi).Sum(x => x.GenelToplam),
            Bekleyen = f.Where(x => x.Durum != FaturaDurumu.Odendi).Sum(x => x.GenelToplam),
            VadesiGecen = f.Where(VadesiGectiMi).Sum(x => x.GenelToplam)
        };
    }

    /// <summary>
    /// Faturaları verilen ölçüte göre gruplar (LINQ GroupBy) ve paylarını hesaplar.
    /// Func&lt;Fatura, string&gt; sayesinde aynı metot hem kategori hem firma için kullanılır.
    /// </summary>
    private static List<DagilimSatiri> Dagit(List<Fatura> faturalar, Func<Fatura, string> olcut, int enFazla = int.MaxValue)
    {
        var toplam = faturalar.Sum(f => f.GenelToplam);
        var gruplar = faturalar.GroupBy(olcut)
            .Select(g => (Ad: g.Key, Adet: g.Count(), Tutar: g.Sum(f => f.GenelToplam)))
            .OrderByDescending(g => g.Tutar).ToList();

        // Çok grup varsa küçükler "Diğerleri" altında toplanır; böylece toplam her zaman tutar.
        if (gruplar.Count > enFazla)
        {
            var kalan = gruplar.Skip(enFazla - 1).ToList();
            gruplar = gruplar.Take(enFazla - 1)
                .Append(($"Diğerleri ({kalan.Count})", kalan.Sum(k => k.Adet), kalan.Sum(k => k.Tutar))).ToList();
        }
        return gruplar.Select(g => new DagilimSatiri(g.Ad, g.Adet, g.Tutar,
            toplam == 0 ? 0 : Math.Round(g.Tutar / toplam * 100, 1))).ToList();
    }

    private static string KategoriAdi(Fatura f) => f.Kategori?.Ad ?? "(Kategorisiz)";

    private static bool VadesiGectiMi(Fatura f) =>
        f.Durum is FaturaDurumu.Taslak or FaturaDurumu.Onaylandi && f.SonOdemeTarihi < DateTime.Today;

    private static RaporSatiri Satir(Fatura f) => new()
    {
        FaturaNo = f.FaturaNo,
        Firma = f.Firma.Unvan,
        Kategori = f.Kategori?.Ad ?? "",
        FaturaTarihi = f.FaturaTarihi,
        SonOdemeTarihi = f.SonOdemeTarihi,
        AraToplam = f.AraToplam,
        KdvTutari = f.KdvTutari,
        GenelToplam = f.GenelToplam,
        ParaBirimi = f.ParaBirimi,
        Durum = f.Durum,
        VadesiGecti = VadesiGectiMi(f)
    };
}
