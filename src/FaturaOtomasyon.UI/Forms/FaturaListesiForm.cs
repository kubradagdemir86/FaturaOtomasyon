using System.Diagnostics;
using DevExpress.Data;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;
using FaturaOtomasyon.Business.Services;
using FaturaOtomasyon.Entities.DTOs;
using FaturaOtomasyon.Entities.Entities;
using FaturaOtomasyon.Entities.Enums;
using FaturaOtomasyon.UI.Base;
using FaturaOtomasyon.UI.Yardimcilar;

namespace FaturaOtomasyon.UI.Forms;

/// <summary>
/// Faturaların listelendiği, filtrelendiği ve yönetildiği ana ekran.
/// GridControl özellikleri: arama paneli, sütun filtreleri, gruplama, alt toplamlar,
/// koşullu renklendirme (vadesi geçenler kırmızı) ve Excel'e aktarma.
/// </summary>
public class FaturaListesiForm : BaseForm, IYenilenebilir
{
    private readonly GridControl _grid;
    private readonly GridView _gorunum;

    // Filtre kontrolleri
    private readonly DateEdit _dtBaslangic = new() { Width = 110 };
    private readonly DateEdit _dtBitis = new() { Width = 110 };
    private readonly LookUpEdit _cmbFirma = new() { Width = 220 };
    private readonly LookUpEdit _cmbKategori = new() { Width = 160 };
    private readonly ImageComboBoxEdit _cmbDurum = new() { Width = 120 };

    public FaturaListesiForm()
    {
        Text = "Faturalar";

        (_grid, _gorunum) = Arayuz.ListeOlustur();
        SutunlariOlustur();
        _gorunum.DoubleClick += async (_, _) => await DuzenleAsync();

        FiltreleriHazirla();

        var filtreCubugu = Arayuz.AracCubugu(
            Etiket("Tarih:"), _dtBaslangic, Etiket("–"), _dtBitis,
            Etiket("Firma:"), _cmbFirma,
            Etiket("Kategori:"), _cmbKategori,
            Etiket("Durum:"), _cmbDurum,
            Arayuz.Buton("Filtrele", Ikonlar.Filtre, async (_, _) => await YenileAsync()),
            Arayuz.Buton("Temizle", Ikonlar.FiltreTemizle, async (_, _) => await FiltreleriTemizleAsync()));

        var islemCubugu = Arayuz.AracCubugu(
            Arayuz.Buton("Yeni Fatura", Ikonlar.Yeni, async (_, _) => await YeniAsync()),
            Arayuz.Buton("Düzenle", Ikonlar.Duzenle, async (_, _) => await DuzenleAsync()),
            Arayuz.Buton("Sil", Ikonlar.Sil, async (_, _) => await SilAsync()),
            Arayuz.Buton("Ödendi İşaretle", Ikonlar.Onay, async (_, _) => await OdendiAsync()),
            Arayuz.Buton("İptal Et", Ikonlar.Iptal, async (_, _) => await IptalEtAsync()),
            Arayuz.Buton("Excel'e Aktar", Ikonlar.Excel, (_, _) => ExceleAktar()),
            Arayuz.Buton("Yenile", Ikonlar.Yenile, async (_, _) => await YenileAsync()));

        // Dock sırası: Fill olan en önce, en üstte görünecek olan en son eklenir.
        Controls.Add(_grid);
        Controls.Add(filtreCubugu);
        Controls.Add(islemCubugu);
    }

    private static LabelControl Etiket(string yazi) =>
        new() { Text = yazi, Padding = new Padding(0, 4, 0, 0) };

    // ================================================================== Liste
    private void SutunlariOlustur()
    {
        var g = _gorunum;
        var colNo = Arayuz.Sutun(g, nameof(FaturaSatiri.FaturaNo), "Fatura No", genislik: 140);
        Arayuz.Sutun(g, nameof(FaturaSatiri.FirmaUnvan), "Firma", genislik: 220);
        Arayuz.Sutun(g, nameof(FaturaSatiri.KategoriAd), "Kategori");
        Arayuz.Sutun(g, nameof(FaturaSatiri.FaturaTarihi), "Fatura Tarihi", "d");
        Arayuz.Sutun(g, nameof(FaturaSatiri.SonOdemeTarihi), "Son Ödeme", "d");
        Arayuz.Sutun(g, nameof(FaturaSatiri.AraToplam), "Ara Toplam", "n2");
        Arayuz.Sutun(g, nameof(FaturaSatiri.KdvTutari), "KDV", "n2");
        var colGenel = Arayuz.Sutun(g, nameof(FaturaSatiri.GenelToplam), "Genel Toplam", "n2");
        Arayuz.Sutun(g, nameof(FaturaSatiri.ParaBirimi), "PB", genislik: 45);
        Arayuz.Sutun(g, nameof(FaturaSatiri.Durum), "Durum");
        var colUyari = Arayuz.Sutun(g, nameof(FaturaSatiri.UyariSayisi), "Uyarı", genislik: 50);
        var colVade = Arayuz.Sutun(g, nameof(FaturaSatiri.VadeDurumu), "Vade Durumu");

        // Alt toplam satırı (footer): fatura sayısı ve toplam tutar.
        g.OptionsView.ShowFooter = true;
        colNo.Summary.Add(SummaryItemType.Count, nameof(FaturaSatiri.FaturaNo), "{0} fatura");
        colGenel.Summary.Add(SummaryItemType.Sum, nameof(FaturaSatiri.GenelToplam), "{0:n2}");

        // Koşullu biçimlendirme (Format Rules)
        g.FormatRules.Add(Kural(colVade, "[VadeDurumu] = 'Vadesi geçti'", Color.Firebrick, tumSatir: true, kalin: true));
        g.FormatRules.Add(Kural(colVade, "StartsWith([VadeDurumu], 'Son ')", Color.DarkOrange, tumSatir: true));
        g.FormatRules.Add(Kural(colVade, "[Durum] = 'İptal'", Color.Gray, tumSatir: true));
        g.FormatRules.Add(Kural(colUyari, "[UyariSayisi] > 0", Color.DarkOrange, tumSatir: false, kalin: true));
    }

    private static GridFormatRule Kural(GridColumn sutun, string ifade, Color renk, bool tumSatir, bool kalin = false)
    {
        var kural = new FormatConditionRuleExpression { Expression = ifade };
        kural.Appearance.ForeColor = renk;
        kural.Appearance.Options.UseForeColor = true;
        if (kalin)
        {
            kural.Appearance.Font = new Font(DevExpress.Utils.AppearanceObject.DefaultFont, FontStyle.Bold);
            kural.Appearance.Options.UseFont = true;
        }
        return new GridFormatRule { Column = sutun, ApplyToRow = tumSatir, Rule = kural };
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

        // Boş tarih kutusu "tarih filtresi yok" demektir; kullanıcı silebilsin diye.
        _dtBaslangic.Properties.AllowNullInput = DevExpress.Utils.DefaultBoolean.True;
        _dtBitis.Properties.AllowNullInput = DevExpress.Utils.DefaultBoolean.True;
        _dtBaslangic.Properties.NullValuePrompt = "Başlangıç";
        _dtBitis.Properties.NullValuePrompt = "Bitiş";
    }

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

    /// <summary>
    /// Filtreleri "hepsi" durumuna getirir. Form ekrana geldikten SONRA da çağrılır;
    /// çünkü DevExpress editörleri ilk gösterimde boş değeri bugünün tarihiyle doldurabiliyor.
    /// </summary>
    private void FiltreleriSifirla()
    {
        _dtBaslangic.EditValue = null;
        _dtBitis.EditValue = null;
        _cmbFirma.EditValue = null;
        _cmbKategori.EditValue = null;
        _cmbDurum.SelectedIndex = 0;   // "Tümü"
    }

    // ================================================================== Veri
    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        FiltreleriSifirla();
        await YenileAsync();
    }

    public async Task YenileAsync()
    {
        await GuvenliCalistirAsync(async () =>
        {
            // Filtre listelerini de yenile (yeni firma eklenmiş olabilir); seçimi koru.
            var seciliFirma = _cmbFirma.EditValue;
            _cmbFirma.Properties.DataSource = await Servis<IFirmaService>().TumunuGetirAsync();
            _cmbFirma.EditValue = seciliFirma;
            _cmbKategori.Properties.DataSource ??= await Servis<IKategoriService>().TumunuGetirAsync();

            var faturalar = await Servis<IFaturaService>().ListeleAsync(FiltreyiOku());
            _grid.DataSource = faturalar.Select(FaturaSatiri.Olustur).ToList();
        });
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
            _grid.ExportToXlsx(dialog.FileName);   // Ekranda görünen filtre ve gruplama aynen aktarılır.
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

        public static FaturaSatiri Olustur(Fatura f)
        {
            return new FaturaSatiri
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
        }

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
