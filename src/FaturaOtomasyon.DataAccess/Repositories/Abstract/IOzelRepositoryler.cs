using FaturaOtomasyon.Entities.DTOs;
using FaturaOtomasyon.Entities.Entities;

namespace FaturaOtomasyon.DataAccess.Repositories.Abstract;

// Bu arayüzler IRepository<T>'deki ortak metotları MİRAS alır
// ve sadece o tabloya özgü sorguları ekler.

public interface IFirmaRepository : IRepository<Firma>
{
    /// <summary>Yalnızca göstermek için: her seferinde veritabanındaki güncel hali getirir.</summary>
    Task<List<Firma>> ListeleAsync();

    Task<Firma?> VergiNoIleGetirAsync(string vergiNo);
    Task<bool> FaturasiVarMiAsync(int firmaId);
}

public interface IKategoriRepository : IRepository<Kategori>
{
    Task<bool> FaturasiVarMiAsync(int kategoriId);
}

public interface IFaturaRepository : IRepository<Fatura>
{
    /// <summary>Faturayı firma, kategori, kalemler, belge ve uyarılarıyla birlikte getirir.</summary>
    Task<Fatura?> DetayliGetirAsync(int id);

    Task<List<Fatura>> FiltreleAsync(FaturaFiltresi filtre);

    /// <summary>Aynı firmada aynı fatura numarası var mı? (haricId: güncellenen faturanın kendisi hariç)</summary>
    Task<bool> AyniNumaraVarMiAsync(int firmaId, string faturaNo, int haricId = 0);

    Task<bool> EttnVarMiAsync(Guid ettn, int haricId = 0);

    /// <summary>Aynı firma, aynı tarih ve aynı tutarlı faturalar (muhtemel mükerrer).</summary>
    Task<List<Fatura>> BenzerleriGetirAsync(int firmaId, DateTime tarih, decimal genelToplam, int haricId = 0);
}

public interface IBelgeRepository : IRepository<Belge>
{
    /// <summary>Aynı içerikteki belgeyi, bağlı olduğu faturayla birlikte getirir (yoksa null).</summary>
    Task<Belge?> HashIleGetirAsync(string dosyaHash);
}
