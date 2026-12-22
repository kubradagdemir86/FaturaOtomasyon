using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace FaturaOtomasyon.DataAccess.Context;

/// <summary>
/// Sadece "dotnet ef migrations" komutları için kullanılır (uygulama çalışırken kullanılmaz).
/// Bağlantı cümlesini UI projesindeki appsettings.Local.json dosyasından okur (GitHub'a gönderilmez);
/// böylece bağlantı cümlesi tek bir yerde durur.
/// </summary>
public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var uiKlasoru = Path.GetFullPath(
            Path.Combine(Directory.GetCurrentDirectory(), "..", "FaturaOtomasyon.UI"));

        var ayarlar = new ConfigurationBuilder()
            .SetBasePath(uiKlasoru)
            .AddJsonFile("appsettings.Local.json", optional: false)
            .Build();

        var baglantiCumlesi = ayarlar.GetConnectionString("FaturaDb")
            ?? throw new InvalidOperationException("appsettings.Local.json içinde 'FaturaDb' bağlantı cümlesi bulunamadı.");

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(baglantiCumlesi)
            .Options;

        return new AppDbContext(options);
    }
}
