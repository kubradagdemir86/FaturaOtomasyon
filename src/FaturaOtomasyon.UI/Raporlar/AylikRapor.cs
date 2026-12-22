using System.ComponentModel;
using DevExpress.Utils;
using DevExpress.XtraCharts;
using DevExpress.XtraReports.UI;
using FaturaOtomasyon.Entities.DTOs;
using FaturaOtomasyon.UI.Yardimcilar;

namespace FaturaOtomasyon.UI.Raporlar;

/// <summary>Bir ayın özeti: toplamlar, ödeme durumu, kategori ve firma dağılımı, fatura listesi, uyarılar.</summary>
[DesignerCategory("Code")]
public class AylikRapor : RaporSablonu
{
    public AylikRapor(FaturaRaporu veri) : base(veri, $"Aylık Fatura Raporu: {veri.Baslangic:MMMM yyyy}") { }

    protected override void IcerikEkle(FaturaRaporu veri)
    {
        Bolum("Özet ve Ödeme Durumu");
        Tablo(new[] { "Para Birimi", "Fatura Sayısı", "Ara Toplam", "KDV", "Genel Toplam", "Ödenen", "Bekleyen", "Vadesi Geçen" },
            new[] { 11f, 11, 13, 13, 13, 13, 13, 13 },
            veri.Toplamlar.Select(t => new[]
            {
                t.ParaBirimi, t.Adet.ToString(), Para(t.AraToplam), Para(t.Kdv), Para(t.GenelToplam),
                Para(t.Odenen), Para(t.Bekleyen), Para(t.VadesiGecen)
            }));
        Yazi(DegisimYazisi(veri) + (veri.IptalSayisi > 0 ? $"   İptal edilen fatura: {veri.IptalSayisi}." : "") +
             "   Bekleyen tutar, vadesi geçenleri de içerir.", 8.5f, false, Renkler.Gri, 22);

        if (veri.Kategoriler.Count > 0)
        {
            Bolum("Kategoriye Göre Dağılım (TL)");
            Tablo(new[] { "Kategori", "Adet", "Tutar", "Pay" }, new[] { 46f, 12, 26, 16 },
                veri.Kategoriler.Select(DagilimHucreleri), 520, KategoriGrafigi(veri.Kategoriler));

            Bolum("Firmaya Göre Dağılım (TL)");
            Tablo(new[] { "Firma", "Adet", "Tutar", "Pay" }, new[] { 60f, 10, 18, 12 }, veri.Firmalar.Select(DagilimHucreleri));
        }

        FaturaListesi(veri);
        Liste("Kontrol Gerektiren Faturalar", veri.Uyarilar, "Uyarısı olan fatura yok.",
            new Sutun("Fatura No", nameof(RaporUyarisi.FaturaNo), 16),
            new Sutun("Firma", nameof(RaporUyarisi.Firma), 24),
            new Sutun("Uyarı", nameof(RaporUyarisi.Mesaj), 60));
    }

    private static string[] DagilimHucreleri(DagilimSatiri d) =>
        new[] { d.Ad, d.Adet.ToString(), Para(d.Tutar), $"%{d.Yuzde:n1}" };

    private static string DegisimYazisi(FaturaRaporu veri) => veri.DegisimYuzdesi switch
    {
        null => "Önceki ayda TL fatura olmadığı için karşılaştırma yapılamadı.",
        0 => $"Toplam, önceki ayla aynı ({Para(veri.OncekiDonemToplami!.Value)} TL).",
        var d => $"Önceki aya göre %{Math.Abs(d.Value):n1} {(d > 0 ? "artış" : "azalış")} (önceki ay: {Para(veri.OncekiDonemToplami!.Value)} TL)."
    };

    private static XRChart KategoriGrafigi(List<DagilimSatiri> kategoriler)
    {
        var grafik = new XRChart { Borders = DevExpress.XtraPrinting.BorderSide.None };
        grafik.Legend.Visibility = DefaultBoolean.False;
        grafik.Series.Add(Grafikler.Seri(kategoriler.Select(k => (k.Ad, k.Tutar)), yatay: true));
        Grafikler.EksenleriAyarla((XYDiagram)grafik.Diagram, yatay: true);
        return grafik;
    }
}
