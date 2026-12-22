namespace FaturaOtomasyon.Business.YapayZeka;

/// <summary>
/// Gemini ayarları. API anahtarı BİLEREK burada ya da appsettings.json'da tutulmaz:
/// Windows kullanıcı ortam değişkeninden okunur, böylece koda ve GitHub'a hiç girmez.
/// </summary>
public class GeminiAyarlari
{
    public const string AnahtarDegiskeni = "GEMINI_API_KEY";
    public const string VarsayilanModel = "gemini-3.5-flash-lite";

    public string Model { get; init; } = VarsayilanModel;

    /// <summary>
    /// Anahtarı her seferinde yeniden okur. Önce bu programın ortamına, sonra Windows kullanıcı ayarına bakar;
    /// ikincisi sayesinde anahtar yeni eklendiyse programı ya da bilgisayarı yeniden başlatmak gerekmez.
    /// </summary>
    public virtual string? AnahtarGetir()
    {
        var anahtar = Environment.GetEnvironmentVariable(AnahtarDegiskeni);
        if (string.IsNullOrWhiteSpace(anahtar) && OperatingSystem.IsWindows())
            anahtar = Environment.GetEnvironmentVariable(AnahtarDegiskeni, EnvironmentVariableTarget.User);
        return string.IsNullOrWhiteSpace(anahtar) ? null : anahtar.Trim();
    }
}
