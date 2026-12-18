using FaturaOtomasyon.DataAccess.Context;
using FaturaOtomasyon.DataAccess.Repositories.Abstract;
using FaturaOtomasyon.DataAccess.Repositories.Concrete;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FaturaOtomasyon.DataAccess;

/// <summary>
/// Veri erişim katmanının nesnelerini bağımlılık kabına (DI container) kaydeder.
/// "IFirmaRepository istenirse FirmaRepository ver" gibi eşleştirmeler burada yapılır.
/// </summary>
public static class VeriErisimKayitlari
{
    public static IServiceCollection AddVeriErisim(this IServiceCollection services, string baglantiCumlesi)
    {
        // Scoped: her "kapsam" (bizde her form) için bir DbContext oluşturulur, form kapanınca atılır.
        services.AddDbContext<AppDbContext>(o => o.UseSqlServer(baglantiCumlesi));

        services.AddScoped<IFirmaRepository, FirmaRepository>();
        services.AddScoped<IKategoriRepository, KategoriRepository>();
        services.AddScoped<IFaturaRepository, FaturaRepository>();
        services.AddScoped<IBelgeRepository, BelgeRepository>();

        return services;
    }
}
