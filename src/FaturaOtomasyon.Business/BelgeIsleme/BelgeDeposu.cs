using FaturaOtomasyon.Business.Exceptions;
using FaturaOtomasyon.Entities.DTOs;

namespace FaturaOtomasyon.Business.BelgeIsleme;

/// <param name="Klasor">Onaylanan belgelerin kopyalanacağı klasör.</param>
public record BelgeDeposuAyarlari(string Klasor)
{
    public static string VarsayilanKlasor => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "FaturaOtomasyon", "Belgeler");
}

/// <summary>
/// Belge dosyalarını diskte saklar. Veritabanına dosyanın kendisi değil yalnızca yolu yazılır;
/// böylece veritabanı küçük ve hızlı kalır.
/// </summary>
public class BelgeDeposu
{
    private readonly BelgeDeposuAyarlari _ayarlar;
    public BelgeDeposu(BelgeDeposuAyarlari ayarlar) => _ayarlar = ayarlar;

    /// <summary>Belgeyi depoya yazar ve tam yolunu döndürür. Ad olarak içeriğin özeti kullanılır, çakışma olmaz.</summary>
    public async Task<string> YazAsync(BelgeOkumaSonucu belge)
    {
        var yol = Path.GetFullPath(Path.Combine(_ayarlar.Klasor, DateTime.Today.ToString("yyyy-MM"),
            $"{belge.DosyaHash[..32]}.{belge.BelgeTuru.ToString().ToLowerInvariant()}"));
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(yol)!);
            await File.WriteAllBytesAsync(yol, belge.Icerik);
            return yol;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new BelgeOkumaException($"Belge kaydedilemedi: {ex.Message}", ex);
        }
    }

    /// <summary>Dosyayı siler. Dosya açıksa silinemez; bu, işlemi bozacak kadar önemli değildir.</summary>
    public void Sil(string? yol)
    {
        if (string.IsNullOrEmpty(yol)) return;
        try { File.Delete(yol); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }
}
