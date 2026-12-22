using DevExpress.Utils;
using DevExpress.XtraCharts;

namespace FaturaOtomasyon.UI.Yardimcilar;

/// <summary>
/// Özet ekranı ve raporlardaki grafiklerin ortak ayarları. Tek seri olduğu için tek renk kullanılır;
/// değerler çubukların üstünde yazdığından ayrıca renk açıklaması (legend) gerekmez.
/// </summary>
public static class Grafikler
{
    /// <summary>Ekran için çubuk grafik. Uzun isimler (firma, kategori) için yatay kullanılır.</summary>
    public static ChartControl Olustur(string baslik, bool yatay)
    {
        var grafik = new ChartControl
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 14, 14),
            CrosshairEnabled = DefaultBoolean.False,
            ToolTipEnabled = DefaultBoolean.True
        };
        grafik.Legend.Visibility = DefaultBoolean.False;
        grafik.Titles.Add(new ChartTitle
        {
            Text = baslik, Alignment = StringAlignment.Near, DXFont = new DevExpress.Drawing.DXFont("Segoe UI Semibold", 12F)
        });
        grafik.Series.Add(Seri(Array.Empty<(string, decimal)>(), yatay));
        EksenleriAyarla((XYDiagram)grafik.Diagram, yatay);
        return grafik;
    }

    public static void Doldur(ChartControl grafik, IEnumerable<(string Ad, decimal Tutar)> veri)
    {
        var seri = grafik.Series[0];
        seri.Points.BeginUpdate();
        seri.Points.Clear();
        foreach (var (ad, tutar) in veri) seri.Points.Add(new SeriesPoint(ad, (double)tutar));
        seri.Points.EndUpdate();
    }

    public static Series Seri(IEnumerable<(string Ad, decimal Tutar)> veri, bool yatay)
    {
        var seri = new Series("Tutar", ViewType.Bar)
        {
            ArgumentScaleType = ScaleType.Qualitative,   // Metin ekseni: verilen sıra korunur
            LabelsVisibility = DefaultBoolean.True,
            ToolTipPointPattern = "{A}: ₺{V:n2}"
        };
        foreach (var (ad, tutar) in veri) seri.Points.Add(new SeriesPoint(ad, (double)tutar));

        var gorunum = (SideBySideBarSeriesView)seri.View;
        gorunum.Color = Renkler.Mavi;
        gorunum.FillStyle.FillMode = FillMode.Solid;
        gorunum.Border.Visibility = DefaultBoolean.False;
        gorunum.BarWidth = 0.55;

        var etiket = (SideBySideBarSeriesLabel)seri.Label;
        etiket.Position = BarSeriesLabelPosition.Top;
        etiket.TextPattern = yatay ? "{V:n2}" : "{V:#,##0;;}";   // Dikeyde 0 olan aya etiket yazılmaz
        etiket.BackColor = Color.Transparent;
        etiket.Border.Visibility = DefaultBoolean.False;
        etiket.LineVisibility = DefaultBoolean.False;
        etiket.TextColor = Color.FromArgb(90, 90, 90);
        return seri;
    }

    public static void EksenleriAyarla(XYDiagram cizim, bool yatay)
    {
        cizim.Rotated = yatay;
        cizim.DefaultPane.BorderVisible = false;
        cizim.AxisX.Reverse = yatay;                             // Yatayda en büyük değer en üstte
        cizim.AxisX.Tickmarks.Visible = cizim.AxisX.Tickmarks.MinorVisible = false;
        cizim.AxisX.QualitativeScaleOptions.AutoGrid = false;    // Hiçbir ay / kategori adı atlanmasın
        cizim.AxisX.QualitativeScaleOptions.GridSpacing = 1;
        cizim.AxisY.Visibility = DefaultBoolean.False;           // Değerler çubuklarda yazıyor
        cizim.AxisY.GridLines.Visible = false;
        cizim.AxisY.WholeRange.AlwaysShowZeroLevel = true;       // Çubuklar her zaman 0'dan başlar
        cizim.AxisY.WholeRange.SideMarginsValue = 0;
    }
}
