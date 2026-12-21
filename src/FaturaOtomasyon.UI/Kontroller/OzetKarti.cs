using System.ComponentModel;
using DevExpress.LookAndFeel;
using DevExpress.Utils.Svg;
using DevExpress.XtraEditors;

namespace FaturaOtomasyon.UI.Kontroller;

/// <summary>
/// Ekranın üstündeki özet kartı: küçük başlık, büyük değer, alt açıklama ve renkli şerit.
/// Kendi kontrolümüzü DevExpress'in PanelControl sınıfından TÜRETEREK yazdık (KALITIM);
/// başka ekranlarda da (ör. pano) aynı kart tekrar kullanılabilir.
/// </summary>
public class OzetKarti : PanelControl
{
    private readonly LabelControl _lblDeger;
    private readonly LabelControl _lblAlt;

    public OzetKarti(string baslik, SvgImage? ikon, Color vurguRengi)
    {
        Dock = DockStyle.Fill;
        Margin = new Padding(0, 0, 14, 0);
        Padding = new Padding(0);

        // Sol kenardaki renkli şerit
        var serit = new Panel { Dock = DockStyle.Left, Width = 5, BackColor = vurguRengi };

        var lblBaslik = new LabelControl { Text = baslik.ToUpper(new System.Globalization.CultureInfo("tr-TR")), Location = new Point(20, 14) };
        lblBaslik.Appearance.Font = new Font("Segoe UI Semibold", 8.5F);
        lblBaslik.Appearance.ForeColor = DXSkinColors.ForeColors.DisabledText;
        lblBaslik.Appearance.Options.UseFont = lblBaslik.Appearance.Options.UseForeColor = true;
        lblBaslik.ImageOptions.SvgImage = ikon;
        lblBaslik.ImageOptions.SvgImageSize = new Size(16, 16);
        lblBaslik.ImageAlignToText = DevExpress.XtraEditors.ImageAlignToText.LeftCenter;

        _lblDeger = new LabelControl { Text = "–", Location = new Point(18, 38) };
        _lblDeger.Appearance.Font = new Font("Segoe UI Semibold", 20F);
        _lblDeger.Appearance.ForeColor = vurguRengi;
        _lblDeger.Appearance.Options.UseFont = _lblDeger.Appearance.Options.UseForeColor = true;

        _lblAlt = new LabelControl { Text = "", Location = new Point(20, 80) };
        _lblAlt.Appearance.ForeColor = DXSkinColors.ForeColors.DisabledText;
        _lblAlt.Appearance.Options.UseForeColor = true;

        Controls.Add(lblBaslik);
        Controls.Add(_lblDeger);
        Controls.Add(_lblAlt);
        Controls.Add(serit);
    }

    /// <summary>Kartın büyük yazısı (KAPSÜLLEME: etikete dışarıdan doğrudan erişilmez).</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Deger
    {
        get => _lblDeger.Text;
        set => _lblDeger.Text = value;
    }

    /// <summary>Değerin altındaki küçük açıklama.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string AltYazi
    {
        get => _lblAlt.Text;
        set => _lblAlt.Text = value;
    }
}
