using FaturaOtomasyon.Business.BelgeIsleme;
using FaturaOtomasyon.Business.Dogrulama;
using FaturaOtomasyon.Business.Exceptions;
using FaturaOtomasyon.Business.Yardimcilar;
using FaturaOtomasyon.DataAccess.Repositories.Abstract;
using FaturaOtomasyon.Entities.DTOs;
using FaturaOtomasyon.Entities.Entities;
using FaturaOtomasyon.Entities.Enums;
using Microsoft.EntityFrameworkCore;

namespace FaturaOtomasyon.Business.Services;

public class FaturaService : IFaturaService
{
    private readonly IFaturaRepository _faturaRepository;
    private readonly IFirmaRepository _firmaRepository;
    private readonly FaturaDogrulayici _dogrulayici;
    private readonly IBelgeRepository _belgeRepository;
    private readonly BelgeDeposu _belgeDeposu;

    public FaturaService(IFaturaRepository faturaRepository,
                         IFirmaRepository firmaRepository,
                         FaturaDogrulayici dogrulayici,
                         IBelgeRepository belgeRepository,
                         BelgeDeposu belgeDeposu)
    {
        _faturaRepository = faturaRepository;
        _firmaRepository = firmaRepository;
        _dogrulayici = dogrulayici;
        _belgeRepository = belgeRepository;
        _belgeDeposu = belgeDeposu;
    }

    public Task<List<Fatura>> ListeleAsync(FaturaFiltresi filtre) =>
        _faturaRepository.FiltreleAsync(filtre);

    public async Task<Fatura> DetayGetirAsync(int id) =>
        await _faturaRepository.DetayliGetirAsync(id) ?? throw new KayitBulunamadiException("Fatura", id);

    public async Task<DogrulamaRaporu> DogrulaAsync(Fatura fatura)
    {
        await VerileriHazirlaAsync(fatura);
        return await _dogrulayici.DogrulaAsync(fatura);
    }

    public async Task<DogrulamaRaporu> KaydetAsync(Fatura fatura)
    {
        // 1) Doğrula. "Hata" seviyesinde sorun varsa kaydetme.
        var rapor = await DogrulaAsync(fatura);
        if (rapor.HataVarMi)
            throw new DogrulamaException(rapor);

        // 2) Uyarıları faturaya ekle (eski uyarılar silinir, güncel olanlar yazılır).
        //    Vade uyarıları zamanla değiştiği için kaydedilmez; listede anlık hesaplanır.
        fatura.Uyarilar.Clear();
        foreach (var sonuc in rapor.Sonuclar.Where(s => s.Seviye == UyariSeviyesi.Uyari
                                                     && s.Tur != UyariTuru.VadeYaklasiyor))
        {
            fatura.Uyarilar.Add(new DogrulamaUyarisi
            {
                Tur = sonuc.Tur,
                Seviye = sonuc.Seviye,
                Mesaj = sonuc.Mesaj
            });
        }

        // 3) Kullanıcı kaydetmeye karar verdi = onayladı.
        if (fatura.Durum == FaturaDurumu.Taslak)
            fatura.Onayla();

        // 4) Kaydet. Yeni firma varsa EF Core onu da otomatik ekler (ilişkili nesne grafiği).
        if (fatura.Id == 0)
            await _faturaRepository.EkleAsync(fatura);
        else
            _faturaRepository.Guncelle(fatura);

        try
        {
            await _faturaRepository.KaydetAsync();
        }
        catch (DbUpdateException ex) when (VeritabaniHataYardimcisi.BenzersizlikIhlaliMi(ex))
        {
            throw new MukerrerKayitException("Bu fatura (veya belgesi) zaten kayıtlı.", ex);
        }

        return rapor;
    }

    public async Task<DogrulamaRaporu> BelgeyleKaydetAsync(Fatura fatura, BelgeIslemeSonucu islem)
    {
        await _belgeRepository.MukerrerseHataVerAsync(islem.Okuma.DosyaHash);

        // Hatalı faturanın dosyası diske hiç kopyalanmasın diye önce doğrula.
        var rapor = await DogrulaAsync(fatura);
        if (rapor.HataVarMi)
            throw new DogrulamaException(rapor);

        var yol = await _belgeDeposu.YazAsync(islem.Okuma);
        try
        {
            // İlk deneme veritabanı hatasıyla bittiyse belge nesnesi zaten eklidir; ikinci kez oluşturma.
            fatura.Belge ??= new Belge
            {
                OrijinalDosyaAdi = islem.Okuma.DosyaAdi,
                BelgeTuru = islem.Okuma.BelgeTuru,
                DosyaBoyutu = islem.Okuma.DosyaBoyutu,
                DosyaHash = islem.Okuma.DosyaHash,
                HamMetin = islem.Okuma.Metin,
                OcrKullanildiMi = islem.Okuma.OcrKullanildiMi,
                Analizler = islem.Analizler.ToList()
            };
            fatura.Belge.KayitYolu = yol;
            // Fatura, belge ve analizler tek bir işlemde yazılır: ya hepsi kaydolur ya hiçbiri.
            return await KaydetAsync(fatura);
        }
        catch
        {
            _belgeDeposu.Sil(yol);   // Kayıt olmadıysa diskte sahipsiz dosya bırakma.
            throw;
        }
    }

    public async Task SilAsync(int id)
    {
        var fatura = await DetayGetirAsync(id);
        var dosyaYolu = fatura.Belge?.KayitYolu;

        _faturaRepository.Sil(fatura);   // Kalemler, uyarılar, belge kaydı Cascade ile silinir.
        await _faturaRepository.KaydetAsync();

        // Veritabanı silindikten SONRA diskteki dosyayı sil.
        // Dosya silinemezse (açık olabilir) bu kritik değil; işlemi bozmuyoruz.
        _belgeDeposu.Sil(dosyaYolu);
    }

    public Task OdendiIsaretleAsync(int id) => DurumDegistirAsync(id, f => f.OdendiOlarakIsaretle());

    public Task IptalEtAsync(int id) => DurumDegistirAsync(id, f => f.IptalEt());

    /// <summary>
    /// Durum değiştiren metotların ortak kısmı. "Action&lt;Fatura&gt;" bir metodu parametre olarak alır.
    /// </summary>
    private async Task DurumDegistirAsync(int id, Action<Fatura> islem)
    {
        var fatura = await DetayGetirAsync(id);
        try
        {
            islem(fatura);
        }
        catch (InvalidOperationException ex)
        {
            // Entity'nin fırlattığı genel hatayı kendi hata türümüze çeviriyoruz.
            throw new IsKuraliException(ex.Message, ex);
        }
        await _faturaRepository.KaydetAsync();
    }

    /// <summary>
    /// Doğrulamadan önce verileri temizler ve yeni firmayı mevcut firmayla eşleştirir.
    /// </summary>
    private async Task VerileriHazirlaAsync(Fatura fatura)
    {
        fatura.FaturaNo = fatura.FaturaNo?.Trim() ?? string.Empty;
        fatura.ParaBirimi = string.IsNullOrWhiteSpace(fatura.ParaBirimi) ? "TRY" : fatura.ParaBirimi.Trim().ToUpperInvariant();
        fatura.FaturaTarihi = fatura.FaturaTarihi.Date;
        fatura.SonOdemeTarihi = fatura.SonOdemeTarihi?.Date;

        // Faturada yeni bir firma varsa ama aynı vergi numarasıyla kayıtlı bir firma zaten varsa,
        // yeni firma oluşturmak yerine mevcut olanı kullan (aynı firma iki kez kaydedilmesin).
        if (fatura.FirmaId == 0 && fatura.Firma is { Id: 0 } yeniFirma &&
            !string.IsNullOrWhiteSpace(yeniFirma.VergiNo))
        {
            var mevcut = await _firmaRepository.VergiNoIleGetirAsync(yeniFirma.VergiNo.Trim());
            if (mevcut is not null)
            {
                fatura.Firma = mevcut;
                fatura.FirmaId = mevcut.Id;
            }
        }
    }
}
