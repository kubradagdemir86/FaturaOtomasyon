using DevExpress.LookAndFeel;
using DevExpress.Utils;
using DevExpress.Utils.Layout;
using DevExpress.Utils.Svg;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;

namespace FaturaOtomasyon.UI.Yardimcilar;

/// <summary>
/// Formlarda tekrar tekrar yazılacak kontrol oluşturma kodlarını toplar.
/// Böylece her ekranda aynı görünüm ve davranış elde edilir.
/// </summary>
public static class Arayuz
{
    // ------------------------------------------------------------------ Butonlar
    /// <summary>İkonlu, standart görünümlü bir buton oluşturur.</summary>
    public static SimpleButton Buton(string yazi, SvgImage? ikon, EventHandler tiklaninca)
    {
        var buton = new SimpleButton { Text = yazi, AutoSize = true, Padding = new Padding(10, 4, 10, 4) };
        buton.ImageOptions.SvgImage = ikon;
        buton.ImageOptions.SvgImageSize = new Size(18, 18);
        buton.Click += tiklaninca;
        return buton;
    }

    /// <summary>Ekranın ana işlemi için temanın vurgu renginde (mavi) buton.</summary>
    public static SimpleButton AnaButon(string yazi, SvgImage? ikon, EventHandler tiklaninca) =>
        Renklendir(Buton(yazi, ikon, tiklaninca), DXSkinColors.FillColors.Primary);

    /// <summary>Silme gibi geri alınamaz işlemler için kırmızı buton.</summary>
    public static SimpleButton TehlikeButonu(string yazi, SvgImage? ikon, EventHandler tiklaninca) =>
        Renklendir(Buton(yazi, ikon, tiklaninca), DXSkinColors.FillColors.Danger);

    private static SimpleButton Renklendir(SimpleButton buton, Color renk)
    {
        // DXSkinColors: seçili temaya uyumlu renkler. Tema değişince buton rengi de uyum sağlar.
        buton.Appearance.BackColor = renk;
        buton.Appearance.Options.UseBackColor = true;
        return buton;
    }

    // ------------------------------------------------------------------ Yerleşim
    /// <summary>Kontrolleri soldan sağa dizen bir şerit (DevExpress StackPanel).</summary>
    public static StackPanel Serit(params Control[] kontroller)
    {
        var serit = new StackPanel
        {
            Dock = DockStyle.Top,
            Height = 48,
            LayoutDirection = StackPanelLayoutDirection.LeftToRight,
            Padding = new Padding(0, 6, 0, 6),
            UseSkinIndents = true
        };
        foreach (var k in kontroller) serit.Controls.Add(k);
        return serit;
    }

    /// <summary>
    /// Ekranın üstündeki büyük başlık. Sağ tarafa isteğe bağlı butonlar konabilir.
    /// </summary>
    public static Control SayfaBasligi(string baslik, string aciklama, params Control[] sagButonlar)
    {
        var panel = new Panel { Dock = DockStyle.Top, Height = 78, Padding = new Padding(0, 4, 0, 10) };

        var lblBaslik = new LabelControl { Text = baslik, Location = new Point(0, 6), AutoSizeMode = LabelAutoSizeMode.Default };
        lblBaslik.Appearance.Font = new Font("Segoe UI Semibold", 20F);
        lblBaslik.Appearance.Options.UseFont = true;

        var lblAciklama = new LabelControl { Text = aciklama, Location = new Point(2, 48) };
        lblAciklama.Appearance.ForeColor = DXSkinColors.ForeColors.DisabledText;
        lblAciklama.Appearance.Options.UseForeColor = true;

        panel.Controls.Add(lblBaslik);
        panel.Controls.Add(lblAciklama);

        if (sagButonlar.Length > 0)
        {
            // Panel genişliği butonların toplam genişliği kadar olsun; alt başlığın üstünü kapatmasın.
            var genislik = sagButonlar.Sum(b => b.GetPreferredSize(Size.Empty).Width + 12) + 10;
            var butonlar = new StackPanel
            {
                Dock = DockStyle.Right,
                Width = genislik,
                LayoutDirection = StackPanelLayoutDirection.RightToLeft,
                Padding = new Padding(0, 14, 0, 14)
            };
            // RightToLeft dizildiği için sırayı ters ekliyoruz; ilk verilen en solda görünsün.
            foreach (var b in sagButonlar.Reverse()) butonlar.Controls.Add(b);
            panel.Controls.Add(butonlar);
        }
        return panel;
    }

    /// <summary>PNG/JPG baytlarını resim kutusunda gösterir; önceki resmin belleğini boşaltır.</summary>
    public static void ResimGoster(PictureEdit kutu, byte[]? resimBaytlari)
    {
        var eski = kutu.Image;
        kutu.Image = null;
        eski?.Dispose();
        if (resimBaytlari is null) return;

        // Image.FromStream akışın açık kalmasını ister; kopyasını alıp akışı kapatıyoruz.
        using var akis = new System.IO.MemoryStream(resimBaytlari);
        using var resim = Image.FromStream(akis);
        kutu.Image = new Bitmap(resim);
    }

    /// <summary>Özet kartları eşit genişlikte yan yana dizer (DevExpress TablePanel).</summary>
    public static Control KartSirasi(params Control[] kartlar)
    {
        var tablo = new DevExpress.Utils.Layout.TablePanel
        {
            Dock = DockStyle.Top, Height = 118, Padding = new Padding(0, 0, 0, 14)
        };
        tablo.Rows.Add(new DevExpress.Utils.Layout.TablePanelRow(DevExpress.Utils.Layout.TablePanelEntityStyle.Relative, 100));
        for (int i = 0; i < kartlar.Length; i++)
        {
            tablo.Columns.Add(new DevExpress.Utils.Layout.TablePanelColumn(
                DevExpress.Utils.Layout.TablePanelEntityStyle.Relative, 100f / kartlar.Length));
            tablo.Controls.Add(kartlar[i]);
            tablo.SetCell(kartlar[i], 0, i);
        }
        return tablo;
    }

    /// <summary>Etiket (filtre şeritlerinde kutuların önündeki yazılar).</summary>
    public static LabelControl Etiket(string yazi)
    {
        var etiket = new LabelControl { Text = yazi, Padding = new Padding(8, 0, 2, 0) };
        etiket.Appearance.ForeColor = DXSkinColors.ForeColors.DisabledText;
        etiket.Appearance.Options.UseForeColor = true;
        return etiket;
    }

    // ------------------------------------------------------------------ Listeler
    /// <summary>Salt okunur, aranabilir, ferah görünümlü bir liste (GridControl + GridView) oluşturur.</summary>
    public static (GridControl grid, GridView gorunum) ListeOlustur()
    {
        var grid = new GridControl { Dock = DockStyle.Fill };
        var g = new GridView(grid);
        grid.MainView = g;

        g.OptionsBehavior.Editable = false;
        g.OptionsBehavior.AutoPopulateColumns = false;

        // Görünüm: ferah satırlar, dikey çizgi yok, sol gösterge sütunu yok, çift satırlar hafif renkli.
        g.RowHeight = 34;
        g.ColumnPanelRowHeight = 36;
        g.OptionsView.ShowVerticalLines = DefaultBoolean.False;
        g.OptionsView.ShowIndicator = false;
        g.OptionsView.EnableAppearanceEvenRow = true;
        g.OptionsView.ColumnAutoWidth = true;
        g.OptionsView.ShowGroupPanel = false;        // Sağ tık → "Group By Box" ile açılabilir
        g.OptionsView.ShowAutoFilterRow = false;     // Sütun başlığındaki filtre ikonu yeterli
        g.Appearance.HeaderPanel.Font = new Font("Segoe UI Semibold", 9.75F);
        g.Appearance.HeaderPanel.Options.UseFont = true;

        // Arama: üstte her zaman görünen arama kutusu
        g.OptionsFind.AlwaysVisible = true;
        g.OptionsFind.ShowFindButton = false;
        g.OptionsFind.FindNullPrompt = "Ara... (fatura no, firma, kategori)";

        g.OptionsSelection.EnableAppearanceFocusedCell = false;
        g.FocusRectStyle = DrawFocusRectStyle.RowFocus;

        return (grid, g);
    }

    /// <summary>Listeye bir sütun ekler. Biçim verilirse (ör. "n2", "d") sayı/tarih biçimi uygulanır.</summary>
    public static GridColumn Sutun(GridView gorunum, string alan, string baslik, string? bicim = null, int genislik = 0)
    {
        var sutun = gorunum.Columns.AddVisible(alan, baslik);
        if (bicim is not null)
        {
            sutun.DisplayFormat.FormatType = bicim == "d" ? FormatType.DateTime : FormatType.Numeric;
            sutun.DisplayFormat.FormatString = bicim;
        }
        if (genislik > 0) sutun.Width = genislik;
        return sutun;
    }

    /// <summary>
    /// Bir hücreyi "etiket" gibi renklendiren koşullu biçim kuralı.
    /// Örn: Durum = 'Ödendi' ise açık yeşil zemin, koyu yeşil yazı.
    /// </summary>
    public static GridFormatRule RenkKurali(GridColumn sutun, string ifade, Color? zemin, Color yazi,
                                            bool kalin = false, bool ustuCizili = false, bool tumSatir = false)
    {
        var kural = new FormatConditionRuleExpression { Expression = ifade };
        if (zemin is { } z)
        {
            kural.Appearance.BackColor = z;
            kural.Appearance.Options.UseBackColor = true;
        }
        kural.Appearance.ForeColor = yazi;
        kural.Appearance.Options.UseForeColor = true;

        if (kalin || ustuCizili)
        {
            var stil = (kalin ? FontStyle.Bold : FontStyle.Regular) | (ustuCizili ? FontStyle.Strikeout : FontStyle.Regular);
            kural.Appearance.Font = new Font(AppearanceObject.DefaultFont, stil);
            kural.Appearance.Options.UseFont = true;
        }
        return new GridFormatRule { Column = sutun, ApplyToRow = tumSatir, Rule = kural };
    }
}

/// <summary>Uygulamada kullanılan sabit renkler (yumuşak "etiket" tonları).</summary>
public static class Renkler
{
    public static readonly Color YesilZemin = Color.FromArgb(220, 244, 226);
    public static readonly Color YesilYazi = Color.FromArgb(22, 120, 56);
    public static readonly Color MaviZemin = Color.FromArgb(224, 236, 252);
    public static readonly Color MaviYazi = Color.FromArgb(29, 86, 168);
    public static readonly Color KirmiziZemin = Color.FromArgb(253, 226, 225);
    public static readonly Color KirmiziYazi = Color.FromArgb(180, 35, 24);
    public static readonly Color TuruncuZemin = Color.FromArgb(254, 240, 199);
    public static readonly Color TuruncuYazi = Color.FromArgb(181, 71, 8);
    public static readonly Color Gri = Color.FromArgb(130, 130, 130);

    public static readonly Color Mavi = Color.FromArgb(37, 99, 235);
    public static readonly Color Yesil = Color.FromArgb(22, 163, 74);
    public static readonly Color Turuncu = Color.FromArgb(234, 88, 12);
    public static readonly Color Kirmizi = Color.FromArgb(220, 38, 38);
    public static readonly Color Mor = Color.FromArgb(124, 58, 237);
}
