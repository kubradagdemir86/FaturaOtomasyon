using DevExpress.Images;
using DevExpress.Utils.Svg;

namespace FaturaOtomasyon.UI.Yardimcilar;

/// <summary>DevExpress'in hazır SVG ikon kütüphanesinden ikon getirir.</summary>
public static class Ikonlar
{
    public static SvgImage? Fatura => Getir("svgimages/business objects/bo_invoice.svg");
    public static SvgImage? FaturaListesi => Getir("svgimages/business objects/bo_list.svg");
    public static SvgImage? Firma => Getir("svgimages/business objects/bo_vendor.svg");
    public static SvgImage? Kategori => Getir("svgimages/business objects/bo_category.svg");
    public static SvgImage? Yeni => Getir("svgimages/icon builder/actions_add.svg");
    public static SvgImage? Duzenle => Getir("svgimages/icon builder/actions_edit.svg");
    public static SvgImage? Sil => Getir("svgimages/icon builder/actions_delete.svg");
    public static SvgImage? Yenile => Getir("svgimages/icon builder/actions_refresh.svg");
    public static SvgImage? Filtre => Getir("svgimages/icon builder/actions_filter.svg");
    public static SvgImage? FiltreTemizle => Getir("svgimages/dashboards/clearfilter.svg");
    public static SvgImage? Onay => Getir("svgimages/icon builder/actions_checkcircled.svg");
    public static SvgImage? Iptal => Getir("svgimages/icon builder/actions_deletecircled.svg");
    public static SvgImage? Excel => Getir("svgimages/export/exporttoxlsx.svg");
    public static SvgImage? Pdf => Getir("svgimages/export/exporttopdf.svg");
    public static SvgImage? Yazdir => Getir("svgimages/print/print.svg");
    public static SvgImage? Rapor => Getir("svgimages/business objects/bo_report.svg") ?? Getir("svgimages/print/print.svg");
    public static SvgImage? Ozet => Getir("svgimages/business objects/bo_dashboard.svg") ?? Getir("svgimages/chart/charttype_bar.svg");
    public static SvgImage? Kaydet => Getir("svgimages/save/save.svg");
    public static SvgImage? Belge => Getir("svgimages/business objects/bo_document.svg") ?? Getir("svgimages/actions/open.svg");
    public static SvgImage? DosyaAc => Getir("svgimages/actions/open.svg");
    public static SvgImage? Kopyala => Getir("svgimages/edit/copy.svg");
    public static SvgImage? Sure => Getir("svgimages/scheduling/time.svg") ?? Getir("svgimages/icon builder/actions_refresh.svg");
    public static SvgImage? Uyari => Getir("svgimages/icon builder/security_warningcircled1.svg");

    private static SvgImage? Getir(string yol)
    {
        try
        {
            // Kütüphane boşlukları "%20" olarak saklıyor; iki yazımı da deniyoruz.
            return ImageResourceCache.Default.GetSvgImage(yol)
                ?? ImageResourceCache.Default.GetSvgImage(yol.Replace(" ", "%20"));
        }
        catch
        {
            return null; // İkon bulunamazsa buton ikonsuz görünür, uygulama çalışmaya devam eder.
        }
    }
}
