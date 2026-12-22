using FaturaOtomasyon.DataAccess.Context;
using FaturaOtomasyon.DataAccess.Repositories.Abstract;
using FaturaOtomasyon.Entities.DTOs;
using FaturaOtomasyon.Entities.Entities;
using Microsoft.EntityFrameworkCore;

namespace FaturaOtomasyon.DataAccess.Repositories.Concrete;

public class FirmaRepository : Repository<Firma>, IFirmaRepository
{
    public FirmaRepository(AppDbContext context) : base(context) { }

    // Firmaları her zaman ünvana göre sıralı getirmek için temel metodu ezdik (override).
    public override Task<List<Firma>> TumunuGetirAsync() =>
        Tablo.OrderBy(f => f.Unvan).ToListAsync();

    // AsNoTracking: DbContext normalde okuduğu nesneyi hatırlar ve tekrar sorulunca eski halini verir.
    // Liste ekranlarında bu istenmez; başka pencerede yapılan değişiklik hemen görünmeli.
    public Task<List<Firma>> ListeleAsync() =>
        Tablo.AsNoTracking().OrderBy(f => f.Unvan).ToListAsync();

    public Task<Firma?> VergiNoIleGetirAsync(string vergiNo) =>
        Tablo.FirstOrDefaultAsync(f => f.VergiNo == vergiNo);

    public Task<bool> FaturasiVarMiAsync(int firmaId) =>
        Context.Faturalar.AnyAsync(f => f.FirmaId == firmaId);
}

public class KategoriRepository : Repository<Kategori>, IKategoriRepository
{
    public KategoriRepository(AppDbContext context) : base(context) { }

    public override Task<List<Kategori>> TumunuGetirAsync() =>
        Tablo.OrderBy(k => k.Ad).ToListAsync();

    public Task<bool> FaturasiVarMiAsync(int kategoriId) =>
        Context.Faturalar.AnyAsync(f => f.KategoriId == kategoriId);
}

public class FaturaRepository : Repository<Fatura>, IFaturaRepository
{
    public FaturaRepository(AppDbContext context) : base(context) { }

    public Task<Fatura?> DetayliGetirAsync(int id) =>
        Tablo.Include(f => f.Firma)
             .Include(f => f.Kategori)
             .Include(f => f.Kalemler)
             .Include(f => f.Belge)
             .Include(f => f.Uyarilar)
             .FirstOrDefaultAsync(f => f.Id == id);

    public Task<List<Fatura>> FiltreleAsync(FaturaFiltresi filtre)
    {
        // IQueryable: sorgu henüz çalışmadı, sadece "tarif" ediliyor.
        // Koşulları adım adım ekliyoruz; ToListAsync() denince tek bir SQL sorgusu olarak çalışır.
        // AsNoTracking: liste yalnızca gösterim içindir; her yenilemede güncel veri gelsin.
        IQueryable<Fatura> sorgu = Tablo.AsNoTracking()
            .Include(f => f.Firma)
            .Include(f => f.Kategori)
            .Include(f => f.Uyarilar);

        if (filtre.BaslangicTarihi.HasValue)
            sorgu = sorgu.Where(f => f.FaturaTarihi >= filtre.BaslangicTarihi.Value.Date);

        if (filtre.BitisTarihi.HasValue)
            sorgu = sorgu.Where(f => f.FaturaTarihi <= filtre.BitisTarihi.Value.Date);

        if (filtre.FirmaId.HasValue)
            sorgu = sorgu.Where(f => f.FirmaId == filtre.FirmaId.Value);

        if (filtre.KategoriId.HasValue)
            sorgu = sorgu.Where(f => f.KategoriId == filtre.KategoriId.Value);

        if (filtre.Durum.HasValue)
            sorgu = sorgu.Where(f => f.Durum == filtre.Durum.Value);

        if (!string.IsNullOrWhiteSpace(filtre.AramaMetni))
        {
            var metin = filtre.AramaMetni.Trim();
            sorgu = sorgu.Where(f => f.FaturaNo.Contains(metin) || f.Firma.Unvan.Contains(metin));
        }

        return sorgu.OrderByDescending(f => f.FaturaTarihi)
                    .ThenByDescending(f => f.Id)
                    .ToListAsync();
    }

    public Task<bool> AyniNumaraVarMiAsync(int firmaId, string faturaNo, int haricId = 0) =>
        Tablo.AnyAsync(f => f.FirmaId == firmaId && f.FaturaNo == faturaNo && f.Id != haricId);

    public Task<bool> EttnVarMiAsync(Guid ettn, int haricId = 0) =>
        Tablo.AnyAsync(f => f.Ettn == ettn && f.Id != haricId);

    public Task<List<Fatura>> BenzerleriGetirAsync(int firmaId, DateTime tarih, decimal genelToplam, int haricId = 0) =>
        Tablo.Where(f => f.FirmaId == firmaId
                      && f.FaturaTarihi == tarih.Date
                      && f.GenelToplam == genelToplam
                      && f.Id != haricId)
             .ToListAsync();
}

public class BelgeRepository : Repository<Belge>, IBelgeRepository
{
    public BelgeRepository(AppDbContext context) : base(context) { }

    public Task<Belge?> HashIleGetirAsync(string dosyaHash) =>
        Tablo.AsNoTracking().Include(b => b.Fatura).FirstOrDefaultAsync(b => b.DosyaHash == dosyaHash);
}
