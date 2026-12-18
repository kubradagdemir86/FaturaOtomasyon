using FaturaOtomasyon.Business.Exceptions;
using FaturaOtomasyon.Business.Yardimcilar;
using FaturaOtomasyon.DataAccess.Repositories.Abstract;
using FaturaOtomasyon.Entities.Entities;
using Microsoft.EntityFrameworkCore;

namespace FaturaOtomasyon.Business.Services;

public class KategoriService : IKategoriService
{
    private readonly IKategoriRepository _kategoriRepository;

    public KategoriService(IKategoriRepository kategoriRepository)
    {
        _kategoriRepository = kategoriRepository;
    }

    public Task<List<Kategori>> TumunuGetirAsync() => _kategoriRepository.TumunuGetirAsync();

    public async Task KaydetAsync(Kategori kategori)
    {
        kategori.Ad = kategori.Ad?.Trim() ?? string.Empty;

        if (kategori.Ad.Length == 0)
            throw new DogrulamaException("Kategori adı boş olamaz.");

        if (await _kategoriRepository.VarMiAsync(k => k.Ad == kategori.Ad && k.Id != kategori.Id))
            throw new MukerrerKayitException($"'{kategori.Ad}' adında bir kategori zaten var.");

        if (kategori.Id == 0)
            await _kategoriRepository.EkleAsync(kategori);
        else
            _kategoriRepository.Guncelle(kategori);

        try
        {
            await _kategoriRepository.KaydetAsync();
        }
        catch (DbUpdateException ex) when (VeritabaniHataYardimcisi.BenzersizlikIhlaliMi(ex))
        {
            throw new MukerrerKayitException($"'{kategori.Ad}' adında bir kategori zaten var.", ex);
        }
    }

    /// <summary>Kategori silinince o kategorideki faturalar silinmez, kategorisiz kalır.</summary>
    public async Task SilAsync(int id)
    {
        var kategori = await _kategoriRepository.GetirAsync(id)
                       ?? throw new KayitBulunamadiException("Kategori", id);

        _kategoriRepository.Sil(kategori);
        await _kategoriRepository.KaydetAsync();
    }
}
