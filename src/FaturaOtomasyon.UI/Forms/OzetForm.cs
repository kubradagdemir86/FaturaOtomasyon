using DevExpress.Utils.Layout;
using DevExpress.XtraCharts;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using FaturaOtomasyon.Business.Services;
using FaturaOtomasyon.Entities.DTOs;
using FaturaOtomasyon.UI.Base;
using FaturaOtomasyon.UI.Kontroller;
using FaturaOtomasyon.UI.Yardimcilar;

namespace FaturaOtomasyon.UI.Forms;

/// <summary>Özet ekranı (pano): temel sayılar, son 12 ayın grafikleri ve ödeme bekleyen faturalar.</summary>
public class OzetForm : BaseForm, IYenilenebilir
{
    private readonly OzetKarti _kartBuAy = new("Bu Ay", Ikonlar.Fatura, Renkler.Mavi);
    private readonly OzetKarti _kartOdenmemis = new("Ödenmemiş", Ikonlar.Sure, Renkler.Turuncu);
    private readonly OzetKarti _kartGecmis = new("Vadesi Geçen", Ikonlar.Uyari, Renkler.Kirmizi);
    private readonly OzetKarti _kartKontrol = new("Kontrol Gereken", Ikonlar.Onay, Renkler.Mor);

    private readonly ChartControl _grafikAylar = Grafikler.Olustur("Aylık Toplam (son 12 ay, TL)", yatay: false);
    private readonly ChartControl _grafikKategoriler = Grafikler.Olustur("Kategoriler (son 12 ay, TL)", yatay: true);
    private readonly ChartControl _grafikFirmalar = Grafikler.Olustur("Firmalar (son 12 ay, TL)", yatay: true);
    private readonly GridControl _grid;
    private readonly GridView _gorunum;

    public OzetForm()
    {
        Text = "Özet";

        (_grid, _gorunum) = Arayuz.ListeOlustur();
        _grid.Margin = new Padding(0, 0, 14, 14);
        _gorunum.OptionsFind.AlwaysVisible = false;
        _gorunum.OptionsView.ShowViewCaption = true;
        _gorunum.ViewCaption = "Ödeme Bekleyen Faturalar";
        Arayuz.Sutun(_gorunum, nameof(RaporSatiri.Firma), "Firma", genislik: 200);
        Arayuz.Sutun(_gorunum, nameof(RaporSatiri.SonOdemeTarihi), "Son Ödeme", "d", 95);
        Arayuz.Sutun(_gorunum, nameof(RaporSatiri.GenelToplam), "Tutar", "n2", 95);
        Arayuz.Sutun(_gorunum, nameof(RaporSatiri.ParaBirimi), "Birim", genislik: 50);
        _gorunum.FormatRules.Add(Arayuz.RenkKurali(_gorunum.Columns[nameof(RaporSatiri.SonOdemeTarihi)],
            "[VadesiGecti]", Renkler.KirmiziZemin, Renkler.KirmiziYazi, kalin: true));

        // 2 x 2 düzen: pencere büyüdükçe dört alan da eşit büyür.
        var izgara = new TablePanel { Dock = DockStyle.Fill };
        for (int i = 0; i < 2; i++)
        {
            izgara.Rows.Add(new TablePanelRow(TablePanelEntityStyle.Relative, 50));
            izgara.Columns.Add(new TablePanelColumn(TablePanelEntityStyle.Relative, 50));
        }
        Yerlestir(izgara, _grafikAylar, 0, 0);
        Yerlestir(izgara, _grid, 0, 1);
        Yerlestir(izgara, _grafikKategoriler, 1, 0);
        Yerlestir(izgara, _grafikFirmalar, 1, 1);

        Controls.Add(izgara);
        Controls.Add(Arayuz.KartSirasi(_kartBuAy, _kartOdenmemis, _kartGecmis, _kartKontrol));
        Controls.Add(Arayuz.SayfaBasligi("Özet", "Faturaların genel durumu. Grafikler ve toplamlar TL faturaları kapsar."));
    }

    private static void Yerlestir(TablePanel izgara, Control kontrol, int satir, int sutun)
    {
        izgara.Controls.Add(kontrol);
        izgara.SetCell(kontrol, satir, sutun);
    }

    public async Task YenileAsync()
    {
        OzetVerisi? v = null;
        await GuvenliCalistirAsync(async () => v = await Servis<IRaporService>().OzetAsync());
        if (v is null) return;

        _kartBuAy.Deger = $"₺{v.BuAy.GenelToplam:n2}";
        _kartBuAy.AltYazi = $"{v.BuAy.Adet} fatura, KDV ₺{v.BuAy.Kdv:n2}";
        _kartOdenmemis.Deger = $"₺{v.TumZamanlar.Bekleyen:n2}";
        _kartOdenmemis.AltYazi = "Vadesi geçenler dahil";
        _kartGecmis.Deger = $"₺{v.TumZamanlar.VadesiGecen:n2}";
        _kartGecmis.AltYazi = $"{v.VadesiGecenAdet} fatura gecikmiş";
        _kartKontrol.Deger = v.KontrolGerekenAdet.ToString("n0");
        _kartKontrol.AltYazi = "Uyarısı olan fatura";

        Grafikler.Doldur(_grafikAylar, v.Aylar.Select(a => (a.Ay.ToString("MMM"), a.Tutar)));
        Grafikler.Doldur(_grafikKategoriler, v.Kategoriler.Select(k => (k.Ad, k.Tutar)));
        Grafikler.Doldur(_grafikFirmalar, v.Firmalar.Select(f => (f.Ad, f.Tutar)));
        _grid.DataSource = v.OdemeBekleyenler;
    }
}
