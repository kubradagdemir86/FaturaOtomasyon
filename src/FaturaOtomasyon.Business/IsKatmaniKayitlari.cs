using FaturaOtomasyon.Business.Dogrulama;
using FaturaOtomasyon.Business.Services;
using FaturaOtomasyon.DataAccess;
using Microsoft.Extensions.DependencyInjection;

namespace FaturaOtomasyon.Business;

/// <summary>
/// İş katmanının (ve onun altındaki veri katmanının) tüm nesnelerini DI kabına kaydeder.
/// Arayüz katmanı sadece bu metodu çağırır; DataAccess'i doğrudan tanımak zorunda kalmaz.
/// </summary>
public static class IsKatmaniKayitlari
{
    public static IServiceCollection AddIsKatmani(this IServiceCollection services, string baglantiCumlesi)
    {
        services.AddVeriErisim(baglantiCumlesi);

        // Servisler
        services.AddScoped<IFirmaService, FirmaService>();
        services.AddScoped<IKategoriService, KategoriService>();
        services.AddScoped<IFaturaService, FaturaService>();

        // Doğrulama kuralları: aynı arayüz için birden fazla kayıt.
        // FaturaDogrulayici bunların hepsini IEnumerable<IDogrulamaKurali> olarak alır.
        services.AddScoped<IDogrulamaKurali, ZorunluAlanKurali>();
        services.AddScoped<IDogrulamaKurali, TutarTutarliligiKurali>();
        services.AddScoped<IDogrulamaKurali, KdvOraniKurali>();
        services.AddScoped<IDogrulamaKurali, TarihKurali>();
        services.AddScoped<IDogrulamaKurali, VergiNoKurali>();
        services.AddScoped<IDogrulamaKurali, KalemToplamiKurali>();
        services.AddScoped<IDogrulamaKurali, MukerrerFaturaKurali>();
        services.AddScoped<FaturaDogrulayici>();

        return services;
    }
}
