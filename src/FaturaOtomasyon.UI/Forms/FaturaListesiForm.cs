using System.Diagnostics;
using DevExpress.Data;
using DevExpress.Utils.Layout;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using FaturaOtomasyon.Business.Services;
using FaturaOtomasyon.Entities.DTOs;
using FaturaOtomasyon.Entities.Entities;
using FaturaOtomasyon.Entities.Enums;
using FaturaOtomasyon.UI.Base;
using FaturaOtomasyon.UI.Kontroller;
using FaturaOtomasyon.UI.Yardimcilar;

namespace FaturaOtomasyon.UI.Forms;

/// <summary>
/// Faturaların listelendiği, filtrelendiği ve yönetildiği ana ekran.
/// Yukarıdan aşağıya: başlık + işlem butonları, özet kartlar, filtre şeridi, liste.
/// </summary>
public class FaturaListesiForm : BaseForm, IYenilenebilir
{
    private readonly GridControl _grid;
    private readonly GridView _gorunum;
    private bool _ilkYuklemeYapildi;

    // Özet kartlar
    private readonly OzetKarti _kartSayi = new("Fatura", Ikonlar.FaturaListesi, Renkler.Mavi);
    private readonly OzetKarti _kartToplam = new("Toplam Tutar", Ikonlar.Fatura, Renkler.Mor);
    private readonly OzetKarti _kartOdenmemis = new("Ödenmemiş", Ikonlar.Onay, Renkler.Turuncu);
    private readonly OzetKarti _kartGecmis = new("Vadesi Geçen", Ikonlar.Uyari, Renkler.Kirmizi);

    // Filtre kontrolleri
    private readonly DateEdit _dtBaslangic = new() { Width = 135 };
    private readonly DateEdit _dtBitis = new() { Width = 135 };
    private readonly LookUpEdit _cmbFirma = new() { Width = 200 };
    private readonly LookUpEdit _cmbKategori = new() { Width = 155 };
    private readonly ImageComboBoxEdit _cmbDurum = new() { Width = 120 };

    public FaturaListesiForm()
    {
        Text = "Faturalar";

        (_grid, _gorunum) = Arayuz.ListeOlustur();
        SutunlariOlustur();
        _gorunum.DoubleClick += async (_, _) => await DuzenleAsync();
        FiltreleriHazirla();

        var baslik = Arayuz.SayfaBasligi("Faturalar", "Faturaları görüntüleyin, arayın, filtreleyin ve yönetin.",
            Arayuz.AnaButon("Yeni Fatura", Ikonlar.Yeni, async (_, _) => await YeniAsync()),
            Arayuz.Buton("Düzenle", Ikonlar.Duzenle, async (_, _) => await DuzenleAsync()),
            Arayuz.Buton("Ödendi", Ikonlar.Onay, async (_, _) => await OdendiAsync()),
            Arayuz.Buton("İptal Et", Ikonlar.Iptal, async (_, _) => await IptalEtAsync()),
            Arayuz.Buton("Excel", Ikonlar.Excel, (_, _) => ExceleAktar()),
            Arayuz.TehlikeButonu("Sil", Ikonlar.Sil, async (_, _) => await SilAsync()));

        // Filtreler: seçim değişince liste kendiliğinden yenilenir, ayrı "Filtrele" butonuna gerek kalmaz.
        var filtre = Arayuz.Serit(
            Arayuz.Etiket("Filtre:"), _dtBaslangic, _dtBitis, _cmbFirma, _cmbKategori, _cmbDurum,
            Arayuz.Buton("Temizle", Ikonlar.FiltreTemizle, async (_, _) => await FiltreleriTemizleAsync()));

        // Dock sırası: Fill olan en önce; Top olanlar ters sırayla (en son eklenen en üstte).
        Controls.Add(_grid);
        Controls.Add(filtre);
        Controls.Add(KartlariOlustur());
        Controls.Add(baslik);
    }

    /// <summary>Dört özet kartı eşit genişlikte yan yana dizer (DevExpress TablePanel).</summary>
    private Control KartlariOlustur()
    {
        var tablo = new TablePanel { Dock = DockStyle.Top, Height = 118, Padding = new Padding(0, 0, 0, 14) };
        tablo.Rows.Add(new TablePanelRow(TablePanelEntityStyle.Relative, 100));
        var kartlar = new[] { _kartSayi, _kartToplam, _kartOdenmemis, _kartGecmis };
        for (int i = 0; i < kartlar.Length; i++)
        {
            tablo.Columns.Add(new TablePanelColumn(TablePanelEntityStyle.Relative, 25));
            tablo.Controls.Add(kartlar[i]);
            tablo.SetCell(kartlar[i], 0, i);
        }
        return tablo;
    }

    // ================================================================== Liste
    private void SutunlariOlustur()
    {
        var g = _gorunum;
        var colNo = Arayuz.Sutun(g, nameof(FaturaSatiri.FaturaNo), "Fatura No", genislik: 150);
        Arayuz.Sutun(g, nameof(FaturaSatiri.FirmaUnvan), "Firma", genislik: 230);
        Arayuz.Sutun(g, nameof(FaturaSatiri.KategoriAd), "Kategori", genislik: 130);
        Arayuz.Sutun(g, nameof(FaturaSatiri.FaturaTarihi), "Tarih", "d", 95);
        Arayuz.Sutun(g, nameof(FaturaSatiri.SonOdemeTarihi), "Son Ödeme", "d", 95);
        Arayuz.Sutun(g, nameof(FaturaSatiri.KdvTutari), "KDV", "n2", 90);
        var colGenel = Arayuz.Sutun(g, nameof(FaturaSatiri.GenelToplam), "Genel Toplam", "n2", 120);
        var colDurum = Arayuz.Sutun(g, nameof(FaturaSatiri.Durum), "Durum", genislik: 100);
        var colVade = Arayuz.Sutun(g, nameof(FaturaSatiri.VadeDurumu), "Vade", genislik: 115);
        var colUyari = Arayuz.Sutun(g, nameof(FaturaSatiri.UyariSayisi), "Uyarı", genislik: 60);

        colGenel.AppearanceCell.Font = new Font("Segoe UI Semibold", 9.75F);
        colGenel.AppearanceCell.Options.UseFont = true;
        foreach (var c in new[] { colDurum, colVade, colUyari })
        {
            c.AppearanceCell.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
            c.AppearanceCell.Options.UseTextOptions = true;
        }

        // Alt toplam satırı
        g.OptionsView.ShowFooter = true;
        colNo.Summary.Add(SummaryItemType.Count, nameof(FaturaSatiri.FaturaNo), "{0} fatura");
        colGenel.Summary.Add(SummaryItemType.Sum, nameof(FaturaSatiri.GenelToplam), "{0:n2}");

        // Koşullu biçimlendirme: durum ve vade hücreleri renkli "etiket" gibi görünür.
        g.FormatRules.Add(Arayuz.RenkKurali(colDurum, "[Durum] = 'Ödendi'", Renkler.YesilZemin, Renkler.YesilYazi, kalin: true));
        g.FormatRules.Add(Arayuz.RenkKurali(colDurum, "[Durum] = 'Onaylandı'", Renkler.MaviZemin, Renkler.MaviYazi, kalin: true));
        g.FormatRules.Add(Arayuz.RenkKurali(colDurum, "[Durum] = 'İptal'", null, Renkler.Gri, ustuCizili: true, tumSatir: true));
        g.FormatRules.Add(Arayuz.RenkKurali(colVade, "[VadeDurumu] = 'Vadesi geçti'", Renkler.KirmiziZemin, Renkler.KirmiziYazi, kalin: true));
        g.FormatRules.Add(Arayuz.RenkKurali(colVade, "StartsWith([VadeDurumu], 'Son ')", Renkler.TuruncuZemin, Renkler.TuruncuYazi, kalin: true));
        g.FormatRules.Add(Arayuz.RenkKurali(colUyari, "[UyariSayisi] > 0", Renkler.TuruncuZemin, Renkler.TuruncuYazi, kalin: true));
    }

    // ================================================================== Filtreler
    private void FiltreleriHazirla()
    {
        _cmbFirma.Properties.DisplayMember = nameof(Firma.Unvan);
        _cmbFirma.Properties.ValueMember = nameof(Firma.Id);
        _cmbFirma.Properties.NullText = "Tüm firmalar";
        _cmbFirma.Properties.ShowHeader = false;
        _cmbFirma.Properties.Columns.Add(new LookUpColumnInfo(nameof(Firma.Unvan)));

        _cmbKategori.Properties.DisplayMember = nameof(Kategori.Ad);
        _cmbKategori.Properties.ValueMember = nameof(Kategori.Id);
        _cmbKategori.Properties.NullText = "Tüm kategoriler";
        _cmbKategori.Properties.ShowHeader = false;
        _cmbKategori.Properties.Columns.Add(new LookUpColumnInfo(nameof(Kategori.Ad)));

        _cmbDurum.Properties.Items.Add(new ImageComboBoxItem("Tümü", -1));
        foreach (var durum in Enum.GetValues<FaturaDurumu>())
            _cmbDurum.Properties.Items.Add(new ImageComboBoxItem(durum.Ad(), (int)durum));

        // Boş tarih kutusu "tarih filtresi yok" demektir.
        foreach (var tarih in new[] { _dtBaslangic, _dtBitis })
            tarih.Properties.AllowNullInput = DevExpress.Utils.DefaultBoolean.True;
        _dtBaslangic.Properties.NullValuePrompt = "Başlangıç tarihi";
        _dtBitis.Properties.NullValuePrompt = "Bitiş tarihi";

        // Herhangi bir filtre değişince listeyi yenile.
        foreach (var editor in new BaseEdit[] { _dtBaslangic, _dtBitis, _cmbFirma, _cmbKategori, _cmbDurum })
            editor.EditValueChanged += async (_, _) =>
            {
                if (!_filtreDegisiyor && _ilkYuklemeYapildi) await YenileAsync();
            };
    }

    // Filtreler kodla topluca değiştirilirken her biri için ayrı ayrı yenileme yapılmasın.
    private bool _filtreDegisiyor;

    private FaturaFiltresi FiltreyiOku() => new()
    {
        BaslangicTarihi = _dtBaslangic.EditValue as DateTime?,
        BitisTarihi = _dtBitis.EditValue as DateTime?,
        FirmaId = _cmbFirma.EditValue as int?,
        KategoriId = _cmbKategori.EditValue as int?,
        Durum = _cmbDurum.EditValue is int d && d >= 0 ? (FaturaDurumu)d : null
    };

    private async Task FiltreleriTemizleAsync()
    {
        FiltreleriSifirla();
        await YenileAsync();
    }

    private void FiltreleriSifirla()
    {
        _filtreDegisiyor = true;
        _dtBaslangic.EditValue = null;
        _dtBitis.EditValue = null;
        _cmbFirma.EditValue = null;
        _cmbKategori.EditValue = null;
        _cmbDurum.SelectedIndex = 0;   // "Tümü"
        _filtreDegisiyor = false;
    }

    // ================================================================== Veri
    public async Task YenileAsync()
    {
        // İlk yüklemede filtreleri "hepsi" durumuna getir (kontroller ekrana geldikten sonra).
        if (!_ilkYuklemeYapildi)
        {
            FiltreleriSifirla();
            _ilkYuklemeYapildi = true;
        }

        // Yükleme sürerken yeni bir istek gelirse (ör. kullanıcı başka filtre seçti),
        // aynı DbContext'i aynı anda iki kez kullanmamak için isteği sıraya alıyoruz.
        if (_yukleniyor)
        {
            _tekrarGerekli = true;
            return;
        }

        _yukleniyor = true;
        try
        {
            do
            {
                _tekrarGerekli = false;
                await ListeyiYukleAsync();
            } while (_tekrarGerekli);
        }
        finally
        {
            _yukleniyor = false;
        }
    }

    private bool _yukleniyor;
    private bool _tekrarGerekli;

    private async Task ListeyiYukleAsync()
    {
        await GuvenliCalistirAsync(async () =>
        {
            var seciliFirma = _cmbFirma.EditValue;
            _filtreDegisiyor = true;
            _cmbFirma.Properties.DataSource = await Servis<IFirmaService>().TumunuGetirAsync();
            _cmbFirma.EditValue = seciliFirma;
            _filtreDegisiyor = false;
            _cmbKategori.Properties.DataSource ??= await Servis<IKategoriService>().TumunuGetirAsync();

            var faturalar = await Servis<IFaturaService>().ListeleAsync(FiltreyiOku());
            var satirlar = faturalar.Select(FaturaSatiri.Olustur).ToList();
            _grid.DataSource = satirlar;
            _gorunum.BestFitColumns();   // Sütun genişliklerini içeriğe göre ayarla
            KartlariGuncelle(satirlar);
        });
    }

    /// <summary>Özet kartlardaki sayıları listelenen faturalara göre hesaplar (LINQ).</summary>
    private void KartlariGuncelle(List<FaturaSatiri> satirlar)
    {
        var gecerli = satirlar.Where(s => s.Durum != FaturaDurumu.Iptal.Ad()).ToList();
        var odenmemis = gecerli.Where(s => s.Durum == FaturaDurumu.Onaylandi.Ad()).ToList();
        var gecmis = odenmemis.Where(s => s.VadeDurumu == "Vadesi geçti").ToList();

        _kartSayi.Deger = gecerli.Count.ToString("n0");
        _kartSayi.AltYazi = $"{satirlar.Count - gecerli.Count} iptal edilmiş";

        _kartToplam.Deger = $"₺{gecerli.Sum(s => s.GenelToplam):n2}";
        _kartToplam.AltYazi = $"KDV: ₺{gecerli.Sum(s => s.KdvTutari):n2}";

        _kartOdenmemis.Deger = $"₺{odenmemis.Sum(s => s.GenelToplam):n2}";
        _kartOdenmemis.AltYazi = $"{odenmemis.Count} fatura ödeme bekliyor";

        _kartGecmis.Deger = gecmis.Count.ToString("n0");
        _kartGecmis.AltYazi = $"₺{gecmis.Sum(s => s.GenelToplam):n2} gecikmiş ödeme";
    }

    private FaturaSatiri? SeciliSatir => _gorunum.GetFocusedRow() as FaturaSatiri;

    // ================================================================== İşlemler
    private async Task YeniAsync()
    {
        using var form = new FaturaDuzenleForm();
        if (form.ShowDialog(this) == DialogResult.OK)
            await YenileAsync();
    }

    private async Task DuzenleAsync()
    {
        if (SeciliSatir is not { } satir) return;
        using var form = new FaturaDuzenleForm(satir.Id);
        if (form.ShowDialog(this) == DialogResult.OK)
            await YenileAsync();
    }

    private async Task SilAsync()
    {
        if (SeciliSatir is not { } satir) return;
        if (!Onayla($"{satir.FaturaNo} numaralı fatura ve varsa belgesi kalıcı olarak silinecek. Emin misiniz?")) return;

        if (await GuvenliCalistirAsync(() => Servis<IFaturaService>().SilAsync(satir.Id)))
            await YenileAsync();
    }

    private async Task OdendiAsync()
    {
        if (SeciliSatir is not { } satir) return;
        if (!Onayla($"{satir.FaturaNo} numaralı fatura ödendi olarak işaretlensin mi?")) return;

        if (await GuvenliCalistirAsync(() => Servis<IFaturaService>().OdendiIsaretleAsync(satir.Id)))
            await YenileAsync();
    }

    private async Task IptalEtAsync()
    {
        if (SeciliSatir is not { } satir) return;
        if (!Onayla($"{satir.FaturaNo} numaralı fatura iptal edilsin mi?")) return;

        if (await GuvenliCalistirAsync(() => Servis<IFaturaService>().IptalEtAsync(satir.Id)))
            await YenileAsync();
    }

    private void ExceleAktar()
    {
        using var dialog = new XtraSaveFileDialog
        {
            Filter = "Excel Dosyası (*.xlsx)|*.xlsx",
            FileName = $"Faturalar_{DateTime.Now:yyyyMMdd_HHmm}.xlsx"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            _grid.ExportToXlsx(dialog.FileName);   // Ekrandaki filtre ve sıralama aynen aktarılır.
            if (Onayla("Dosya kaydedildi. Şimdi açılsın mı?", "Excel"))
                Process.Start(new ProcessStartInfo(dialog.FileName) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            HataYoneticisi.Goster(ex, this);
        }
    }

    // ================================================================== Liste satırı
    /// <summary>
    /// Listede gösterilecek düz (iç içe olmayan) satır modeli.
    /// Firma ünvanı, durum adı, vade durumu gibi hesaplanmış alanları hazır tutar.
    /// </summary>
    private class FaturaSatiri
    {
        public int Id { get; init; }
        public string FaturaNo { get; init; } = "";
        public string FirmaUnvan { get; init; } = "";
        public string? KategoriAd { get; init; }
        public DateTime FaturaTarihi { get; init; }
        public DateTime? SonOdemeTarihi { get; init; }
        public decimal AraToplam { get; init; }
        public decimal KdvTutari { get; init; }
        public decimal GenelToplam { get; init; }
        public string ParaBirimi { get; init; } = "";
        public string Durum { get; init; } = "";
        public int UyariSayisi { get; init; }
        public string VadeDurumu { get; init; } = "";

        public static FaturaSatiri Olustur(Fatura f) => new()
        {
            Id = f.Id,
            FaturaNo = f.FaturaNo,
            FirmaUnvan = f.Firma.Unvan,
            KategoriAd = f.Kategori?.Ad,
            FaturaTarihi = f.FaturaTarihi,
            SonOdemeTarihi = f.SonOdemeTarihi,
            AraToplam = f.AraToplam,
            KdvTutari = f.KdvTutari,
            GenelToplam = f.GenelToplam,
            ParaBirimi = f.ParaBirimi,
            Durum = f.Durum.Ad(),
            UyariSayisi = f.Uyarilar.Count(u => !u.CozulduMu),
            VadeDurumu = VadeHesapla(f)
        };

        private static string VadeHesapla(Fatura f)
        {
            if (f.Durum is FaturaDurumu.Odendi or FaturaDurumu.Iptal || f.SonOdemeTarihi is null)
                return "";

            var kalan = (f.SonOdemeTarihi.Value.Date - DateTime.Today).Days;
            return kalan switch
            {
                < 0 => "Vadesi geçti",
                0 => "Son gün bugün",
                <= 7 => $"Son {kalan} gün",
                _ => ""
            };
        }
    }
}
