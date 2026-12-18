using DevExpress.Utils;
using DevExpress.Utils.Svg;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;

namespace FaturaOtomasyon.UI.Yardimcilar;

/// <summary>
/// Formlarda tekrar tekrar yazılacak kontrol oluşturma kodlarını toplar.
/// Böylece her listede aynı görünüm ve davranış elde edilir.
/// </summary>
public static class Arayuz
{
    /// <summary>İkonlu bir buton oluşturur.</summary>
    public static SimpleButton Buton(string yazi, SvgImage? ikon, EventHandler tiklaninca)
    {
        var buton = new SimpleButton { Text = yazi, AutoSize = true, Padding = new Padding(6, 2, 6, 2) };
        buton.ImageOptions.SvgImage = ikon;
        buton.ImageOptions.SvgImageSize = new Size(16, 16);
        buton.Click += tiklaninca;
        return buton;
    }

    /// <summary>Formun üstünde butonları yan yana dizen bir araç çubuğu oluşturur.</summary>
    public static Control AracCubugu(params Control[] kontroller)
    {
        var panel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(6),
            WrapContents = true
        };
        foreach (var k in kontroller)
        {
            k.Margin = new Padding(3);
            panel.Controls.Add(k);
        }
        return panel;
    }

    /// <summary>Salt okunur, aranabilir, gruplanabilir bir liste (GridControl + GridView) oluşturur.</summary>
    public static (GridControl grid, GridView gorunum) ListeOlustur()
    {
        var grid = new GridControl { Dock = DockStyle.Fill };
        var gorunum = new GridView(grid);
        grid.MainView = gorunum;

        gorunum.OptionsBehavior.Editable = false;           // Listede doğrudan düzenleme yok
        gorunum.OptionsBehavior.AutoPopulateColumns = false; // Sütunları kendimiz tanımlıyoruz
        gorunum.OptionsFind.AlwaysVisible = true;            // Üstte arama kutusu
        gorunum.OptionsView.ShowAutoFilterRow = true;        // Her sütunun altında filtre satırı
        gorunum.OptionsView.ShowGroupPanel = true;           // Sütun sürükleyip gruplama
        gorunum.OptionsView.ColumnAutoWidth = true;
        gorunum.OptionsSelection.EnableAppearanceFocusedCell = false;
        gorunum.FocusRectStyle = DrawFocusRectStyle.RowFocus;
        gorunum.GroupPanelText = "Gruplamak için bir sütun başlığını buraya sürükleyin";

        return (grid, gorunum);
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
}
