using System.Linq.Expressions;
using FaturaOtomasyon.Entities.Base;

namespace FaturaOtomasyon.DataAccess.Repositories.Abstract;

/// <summary>
/// Tüm tablolar için ortak CRUD işlemleri.
/// "T" bir tür parametresidir (GENERICS): aynı arayüz Firma için de, Fatura için de çalışır.
/// "where T : BaseEntity" kısıtı sayesinde T her zaman Id'si olan bir varlık olmak zorundadır.
/// </summary>
public interface IRepository<T> where T : BaseEntity
{
    Task<T?> GetirAsync(int id);
    Task<List<T>> TumunuGetirAsync();
    Task<List<T>> BulAsync(Expression<Func<T, bool>> kosul);
    Task<bool> VarMiAsync(Expression<Func<T, bool>> kosul);

    Task EkleAsync(T varlik);
    void Guncelle(T varlik);
    void Sil(T varlik);

    /// <summary>Bekleyen tüm değişiklikleri tek seferde veritabanına yazar.</summary>
    Task<int> KaydetAsync();
}
