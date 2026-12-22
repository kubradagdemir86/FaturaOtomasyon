using FaturaOtomasyon.Business.Exceptions;
using FaturaOtomasyon.Business.Yardimcilar;
using FaturaOtomasyon.DataAccess.Repositories.Abstract;
using FaturaOtomasyon.Entities.Entities;
using Microsoft.EntityFrameworkCore;

namespace FaturaOtomasyon.Business.Services;

public class FirmaService : IFirmaService
{
    private readonly IFirmaRepository _firmaRepository;

    public FirmaService(IFirmaRepository firmaRepository)
    {
        _firmaRepository = firmaRepository;
    }

    public Task<List<Firma>> TumunuGetirAsync() => _firmaRepository.TumunuGetirAsync();

    public Task<List<Firma>> ListeleAsync() => _firmaRepository.ListeleAsync();

    public async Task<Firma> GetirAsync(int id) =>
        await _firmaRepository.GetirAsync(id) ?? throw new KayitBulunamadiException("Firma", id);

    /// <summary>Id 0 ise yeni kayıt ekler, değilse günceller.</summary>
    public async Task KaydetAsync(Firma firma)
    {
        // 1) Verileri temizle
        firma.Unvan = firma.Unvan?.Trim() ?? string.Empty;
        firma.VergiNo = string.IsNullOrWhiteSpace(firma.VergiNo) ? null : firma.VergiNo.Trim();

        // 2) Kuralları kontrol et
        if (firma.Unvan.Length == 0)
            throw new DogrulamaException("Firma ünvanı boş olamaz.");

        if (firma.VergiNo is not null && !VergiNoDogrulayici.GecerliMi(firma.VergiNo))
            throw new DogrulamaException("Vergi numarası geçersiz. VKN 10, TCKN 11 haneli olmalı ve kontrol hanesi tutmalı.");

        if (firma.VergiNo is not null &&
            await _firmaRepository.VarMiAsync(f => f.VergiNo == firma.VergiNo && f.Id != firma.Id))
            throw new MukerrerKayitException($"{firma.VergiNo} vergi numaralı bir firma zaten kayıtlı.");

        // 3) Kaydet
        if (firma.Id == 0)
            await _firmaRepository.EkleAsync(firma);
        else
            _firmaRepository.Guncelle(firma);

        try
        {
            await _firmaRepository.KaydetAsync();
        }
        catch (DbUpdateException ex) when (VeritabaniHataYardimcisi.BenzersizlikIhlaliMi(ex))
        {
            throw new MukerrerKayitException("Bu vergi numarasıyla kayıtlı bir firma zaten var.", ex);
        }
    }

    public async Task SilAsync(int id)
    {
        var firma = await GetirAsync(id);

        if (await _firmaRepository.FaturasiVarMiAsync(id))
            throw new IsKuraliException($"'{firma.Unvan}' firmasına ait faturalar var. Önce faturaları silmelisiniz.");

        _firmaRepository.Sil(firma);
        await _firmaRepository.KaydetAsync();
    }
}
