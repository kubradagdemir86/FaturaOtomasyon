using System.Linq.Expressions;
using FaturaOtomasyon.DataAccess.Context;
using FaturaOtomasyon.DataAccess.Repositories.Abstract;
using FaturaOtomasyon.Entities.Base;
using Microsoft.EntityFrameworkCore;

namespace FaturaOtomasyon.DataAccess.Repositories.Concrete;

/// <summary>
/// IRepository&lt;T&gt; arayüzünün EF Core ile yazılmış genel uygulaması.
/// Özel repository'ler bu sınıftan türer, ortak metotları tekrar yazmazlar.
/// </summary>
public class Repository<T> : IRepository<T> where T : BaseEntity
{
    // "protected": sadece bu sınıf ve ondan türeyen sınıflar erişebilir (KAPSÜLLEME).
    protected readonly AppDbContext Context;
    protected readonly DbSet<T> Tablo;

    public Repository(AppDbContext context)
    {
        Context = context;
        Tablo = context.Set<T>();
    }

    // "virtual": türeyen sınıf isterse bu metodu kendi ihtiyacına göre değiştirebilir (override).
    public virtual Task<T?> GetirAsync(int id) =>
        Tablo.FirstOrDefaultAsync(x => x.Id == id);

    public virtual Task<List<T>> TumunuGetirAsync() =>
        Tablo.ToListAsync();

    public Task<List<T>> BulAsync(Expression<Func<T, bool>> kosul) =>
        Tablo.Where(kosul).ToListAsync();

    public Task<bool> VarMiAsync(Expression<Func<T, bool>> kosul) =>
        Tablo.AnyAsync(kosul);

    public async Task EkleAsync(T varlik) =>
        await Tablo.AddAsync(varlik);

    public void Guncelle(T varlik) =>
        Tablo.Update(varlik);

    public void Sil(T varlik) =>
        Tablo.Remove(varlik);

    public Task<int> KaydetAsync() =>
        Context.SaveChangesAsync();
}
