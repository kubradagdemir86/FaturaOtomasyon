using FaturaOtomasyon.Business.BelgeIsleme;
using FaturaOtomasyon.Business.Dogrulama;
using FaturaOtomasyon.Business.Services;
using FaturaOtomasyon.Business.YapayZeka;
using FaturaOtomasyon.DataAccess;
using FaturaOtomasyon.DataAccess.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FaturaOtomasyon.Business;

/// <summary>
/// İş katmanının (ve onun altındaki veri katmanının) tüm nesnelerini DI kabına kaydeder.
/// Arayüz katmanı sadece bu metodu çağırır; DataAccess'i doğrudan tanımak zorunda kalmaz.
/// </summary>
public static class IsKatmaniKayitlari
{
    public static IServiceCollection AddIsKatmani(this IServiceCollection services, string baglantiCumlesi,
        OcrAyarlari? ocrAyarlari = null, GeminiAyarlari? geminiAyarlari = null, BelgeDeposuAyarlari? depoAyarlari = null)
    {
        services.AddVeriErisim(baglantiCumlesi);

        // Belge okuma (Aşama 5). OCR motoru pahalı olduğu için tek örnek (Singleton) kullanılır.
        services.AddSingleton(ocrAyarlari ?? new OcrAyarlari(Path.Combine(AppContext.BaseDirectory, "tessdata")));
        services.AddSingleton<TesseractOcrMotoru>();
        services.AddSingleton<IMetinCikarici, PdfMetinKatmaniCikarici>();
        services.AddSingleton<IMetinCikarici, TaranmisPdfOcrCikarici>();
        services.AddSingleton<IMetinCikarici, GoruntuOcrCikarici>();
        services.AddSingleton<IBelgeOkuyucu, BelgeOkuyucu>();

        services.AddSingleton(depoAyarlari ?? new BelgeDeposuAyarlari(BelgeDeposuAyarlari.VarsayilanKlasor));
        services.AddSingleton<BelgeDeposu>();

        // Alan çıkarma (Aşama 6): önce Gemini, olmazsa kural tabanlı yedek.
        services.AddSingleton(geminiAyarlari ?? new GeminiAyarlari());
        services.AddSingleton(_ => new HttpClient { Timeout = TimeSpan.FromSeconds(45) });
        services.AddSingleton<IFaturaAlanCikarici, GeminiAlanCikarici>();
        services.AddSingleton<IFaturaAlanCikarici, KuralTabanliAlanCikarici>();

        // Servisler
        services.AddScoped<IOrnekVeriService, OrnekVeriService>();
        services.AddScoped<IRaporService, RaporService>();
        services.AddScoped<IBelgeAnalizService, BelgeAnalizService>();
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

    /// <summary>
    /// Veritabanı yoksa oluşturur, bekleyen migration varsa uygular.
    /// Uygulama başka bir bilgisayarda ilk kez açıldığında tabloların hazır olmasını sağlar.
    /// </summary>
    public static void VeritabaniniHazirla(this IServiceProvider servisler)
    {
        using var kapsam = servisler.CreateScope();
        var context = kapsam.ServiceProvider.GetRequiredService<AppDbContext>();
        context.Database.Migrate();
    }
}
