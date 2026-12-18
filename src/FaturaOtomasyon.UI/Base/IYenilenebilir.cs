namespace FaturaOtomasyon.UI.Base;

/// <summary>
/// Verisini yeniden yükleyebilen ekranlar bu arayüzü uygular.
/// Örneğin yeni fatura kaydedilince ana form, açık olan tüm "yenilenebilir" ekranlara haber verir;
/// hangi ekran olduklarını bilmesine gerek yoktur (INTERFACE + ÇOK BİÇİMLİLİK).
/// </summary>
public interface IYenilenebilir
{
    Task YenileAsync();
}
