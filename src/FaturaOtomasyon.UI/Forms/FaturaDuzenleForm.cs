using System.ComponentModel;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraEditors.DXErrorProvider;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraLayout;
using DevExpress.XtraLayout.Utils;
using FaturaOtomasyon.Business.Exceptions;
using FaturaOtomasyon.Business.Services;
using FaturaOtomasyon.Entities.DTOs;
using FaturaOtomasyon.Entities.Entities;
using FaturaOtomasyon.Entities.Enums;
using FaturaOtomasyon.UI.Base;
using FaturaOtomasyon.UI.Yardimcilar;

namespace FaturaOtomasyon.UI.Forms;

/// <summary>
/// Fatura ekleme / güncelleme penceresi.
/// Belgeden okunan bilgiler de bu formda kullanıcının onayına sunulur: solda belge, sağda dolu kutular.
/// </summary>
public class FaturaDuzenleForm : BaseForm
{
    private readonly int _faturaId;
    private Fatura _fatura = new();
    private List<Firma> _firmalar = new();

    // Yalnızca belgeden oluşturulan faturalarda dolu.
    private readonly BelgeIslemeSonucu? _belge;
    private Firma? _onerilenFirma;          // Belgede okunan ama henüz kayıtlı olmayan firma (Id = 0)

    // ---- Kontroller ----
    private readonly SearchLookUpEdit _cmbFirma = new();
    private readonly LookUpEdit _cmbKategori = new();
    private readonly TextEdit _txtFaturaNo = new();
    private readonly TextEdit _txtEttn = new();
    private readonly DateEdit _dtFaturaTarihi = new();
    private readonly DateEdit _dtSonOdeme = new();
    private readonly ComboBoxEdit _cmbParaBirimi = new();
    private readonly CalcEdit _txtAraToplam = new();
    private readonly CalcEdit _txtKdv = new();
    private readonly CalcEdit _txtGenelToplam = new();
    private readonly MemoEdit _txtNotlar = new();

    private readonly GridControl _gridKalemler = new();
    private readonly GridView _gorunumKalemler;
    private readonly BindingList<FaturaKalemi> _kalemler = new();

    private readonly GridControl _gridSonuclar = new();
    private readonly GridView _gorunumSonuclar;

    private TabbedControlGroup _sekmeler = null!;
    private LayoutControlGroup _sonucSayfasi = null!;

    // DXErrorProvider: hatalı kutunun yanında kırmızı / sarı ikon gösterir.
    private readonly DXErrorProvider _hataGosterici = new();
    private readonly Dictionary<string, Control> _alanKontrolleri;

    /// <param name="faturaId">0 ise yeni fatura, değilse düzenlenecek faturanın Id'si.</param>
    public FaturaDuzenleForm(int faturaId = 0)
    {
        _faturaId = faturaId;
        Text = faturaId == 0 ? "Yeni Fatura" : "Fatura Düzenle";
        Size = new Size(1050, 820);
        MinimumSize = new Size(900, 700);

        _gorunumKalemler = new GridView(_gridKalemler);
        _gorunumSonuclar = new GridView(_gridSonuclar);

        EditorleriHazirla();
        KalemListesiniHazirla();
        SonucListesiniHazirla();
        YerlesimiOlustur();

        // Doğrulama sonucundaki alan adını ekrandaki kutuyla eşleştirmek için (Dictionary koleksiyonu).
        _alanKontrolleri = new Dictionary<string, Control>
        {
            [nameof(Fatura.Firma)] = _cmbFirma,
            ["VergiNo"] = _cmbFirma,
            [nameof(Fatura.FaturaNo)] = _txtFaturaNo,
            [nameof(Fatura.Ettn)] = _txtEttn,
            [nameof(Fatura.FaturaTarihi)] = _dtFaturaTarihi,
            [nameof(Fatura.SonOdemeTarihi)] = _dtSonOdeme,
            [nameof(Fatura.KategoriId)] = _cmbKategori,
            [nameof(Fatura.AraToplam)] = _txtAraToplam,
            [nameof(Fatura.KdvTutari)] = _txtKdv,
            [nameof(Fatura.GenelToplam)] = _txtGenelToplam,
        };
    }

    /// <summary>Okunmuş bir belgeden yeni fatura: kutular yapay zekânın önerisiyle dolu açılır.</summary>
    public FaturaDuzenleForm(BelgeIslemeSonucu belge) : this()
    {
        _belge = belge;
        _fatura = belge.TaslakOlustur();
        Text = $"Belgeden Fatura: {belge.Okuma.DosyaAdi}";
        Size = new Size(1560, 860);

        var onizleme = new PictureEdit { Dock = DockStyle.Left, Width = 520 };
        onizleme.Properties.SizeMode = PictureSizeMode.Zoom;
        onizleme.Properties.ShowMenu = false;
        onizleme.Properties.ReadOnly = true;
        onizleme.Properties.NullText = "Önizleme yok";
        Arayuz.ResimGoster(onizleme, belge.Okuma.OnizlemePng);
        Controls.Add(onizleme);
    }

    // ================================================================== Arayüz kurulumu
    private void EditorleriHazirla()
    {
        // Firma: aranabilir açılır liste
        _cmbFirma.Properties.DisplayMember = nameof(Firma.Unvan);
        _cmbFirma.Properties.ValueMember = nameof(Firma.Id);
        _cmbFirma.Properties.NullText = "(Firma seçin)";
        var firmaGorunumu = (GridView)_cmbFirma.Properties.PopupView;
        firmaGorunumu.OptionsBehavior.AutoPopulateColumns = false;
        firmaGorunumu.Columns.AddVisible(nameof(Firma.Unvan), "Ünvan");
        firmaGorunumu.Columns.AddVisible(nameof(Firma.VergiNo), "Vergi No");

        // Kategori
        _cmbKategori.Properties.DisplayMember = nameof(Kategori.Ad);
        _cmbKategori.Properties.ValueMember = nameof(Kategori.Id);
        _cmbKategori.Properties.NullText = "(Seçilmedi)";
        _cmbKategori.Properties.AllowNullInput = DefaultBoolean.True;
        _cmbKategori.Properties.ShowHeader = false;
        _cmbKategori.Properties.Columns.Add(new LookUpColumnInfo(nameof(Kategori.Ad), "Kategori"));

        _cmbParaBirimi.Properties.Items.AddRange(new[] { "TRY", "USD", "EUR" });
        _cmbParaBirimi.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _cmbParaBirimi.EditValue = "TRY";

        _txtEttn.Properties.NullValuePrompt = "e-Fatura / e-Arşiv ise 36 karakterlik ETTN (isteğe bağlı)";

        foreach (var tutar in new[] { _txtAraToplam, _txtKdv, _txtGenelToplam })
        {
            tutar.Properties.Precision = 2;
            tutar.Properties.DisplayFormat.FormatType = FormatType.Numeric;
            tutar.Properties.DisplayFormat.FormatString = "n2";
            tutar.Properties.EditFormat.FormatType = FormatType.Numeric;
            tutar.Properties.EditFormat.FormatString = "n2";
            tutar.EditValue = 0m;
        }

        _dtFaturaTarihi.EditValue = DateTime.Today;

        // Son ödeme tarihi isteğe bağlı: boş bırakılabilmeli ve başlangıçta boş gelmeli.
        // (DevExpress DateEdit, açıkça null verilmezse bugünün tarihini gösterebiliyor.)
        _dtSonOdeme.Properties.AllowNullInput = DefaultBoolean.True;
        _dtSonOdeme.Properties.NullValuePrompt = "Yok (isteğe bağlı)";
        _dtSonOdeme.EditValue = null;
    }

    private void KalemListesiniHazirla()
    {
        _gridKalemler.MainView = _gorunumKalemler;
        _gridKalemler.DataSource = _kalemler;

        var g = _gorunumKalemler;
        g.OptionsBehavior.AutoPopulateColumns = false;
        g.OptionsView.ShowGroupPanel = false;
        g.OptionsView.NewItemRowPosition = NewItemRowPosition.Bottom;   // En altta "yeni satır"
        g.NewItemRowText = "Yeni kalem eklemek için buraya tıklayın";

        Arayuz.Sutun(g, nameof(FaturaKalemi.Aciklama), "Açıklama", genislik: 320);
        Arayuz.Sutun(g, nameof(FaturaKalemi.Miktar), "Miktar", "n2");
        Arayuz.Sutun(g, nameof(FaturaKalemi.BirimFiyat), "Birim Fiyat", "n2");
        Arayuz.Sutun(g, nameof(FaturaKalemi.KdvOrani), "KDV %", "n0");
        Arayuz.Sutun(g, nameof(FaturaKalemi.AraTutar), "Tutar", "n2").OptionsColumn.AllowEdit = false;
        Arayuz.Sutun(g, nameof(FaturaKalemi.KdvTutari), "KDV", "n2").OptionsColumn.AllowEdit = false;

        // Miktar veya fiyat değişince hesaplanan "Tutar" ve "KDV" sütunları yenilensin.
        g.CellValueChanged += (_, e) => g.RefreshRow(e.RowHandle);

        // Delete tuşu seçili kalemi siler.
        g.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Delete && !g.IsNewItemRow(g.FocusedRowHandle))
                g.DeleteSelectedRows();
        };
    }

    private void SonucListesiniHazirla()
    {
        _gridSonuclar.MainView = _gorunumSonuclar;
        var g = _gorunumSonuclar;
        g.OptionsBehavior.Editable = false;
        g.OptionsBehavior.AutoPopulateColumns = false;
        g.OptionsView.ShowGroupPanel = false;
        g.OptionsView.ShowIndicator = false;

        var seviye = Arayuz.Sutun(g, nameof(SonucSatiri.Seviye), "Seviye");
        seviye.Width = 70;
        Arayuz.Sutun(g, nameof(SonucSatiri.Mesaj), "Kontrol Sonucu", genislik: 600);

        // Koşullu biçimlendirme: hatalar kırmızı, uyarılar turuncu.
        g.FormatRules.Add(SatirRengi(seviye, "[Seviye] = 'Hata'", Color.Firebrick));
        g.FormatRules.Add(SatirRengi(seviye, "[Seviye] = 'Uyarı'", Color.DarkOrange));
    }

    private static GridFormatRule SatirRengi(DevExpress.XtraGrid.Columns.GridColumn sutun, string ifade, Color renk)
    {
        var kural = new FormatConditionRuleExpression { Expression = ifade };
        kural.Appearance.ForeColor = renk;
        kural.Appearance.Options.UseForeColor = true;
        return new GridFormatRule { Column = sutun, ApplyToRow = true, Rule = kural };
    }

    private void YerlesimiOlustur()
    {
        var yerlesim = new LayoutControl { Dock = DockStyle.Fill };
        var kok = yerlesim.Root;

        // --- Fatura bilgileri (iki sütunlu) ---
        var bilgiGrubu = kok.AddGroup("Fatura Bilgileri");
        var firma = bilgiGrubu.AddItem("Firma *", _cmbFirma);
        var btnYeniFirma = Arayuz.Buton("Yeni Firma", Ikonlar.Yeni, async (_, _) => await YeniFirmaAsync());
        SabitGenislik(bilgiGrubu.AddItem(string.Empty, btnYeniFirma, firma, InsertType.Right), 150);

        var faturaNo = bilgiGrubu.AddItem("Fatura No *", _txtFaturaNo);
        bilgiGrubu.AddItem("ETTN", _txtEttn, faturaNo, InsertType.Right);

        var tarih = bilgiGrubu.AddItem("Fatura Tarihi *", _dtFaturaTarihi);
        bilgiGrubu.AddItem("Son Ödeme Tarihi", _dtSonOdeme, tarih, InsertType.Right);

        var kategori = bilgiGrubu.AddItem("Kategori", _cmbKategori);
        bilgiGrubu.AddItem("Para Birimi", _cmbParaBirimi, kategori, InsertType.Right);

        // --- Tutarlar ---
        var tutarGrubu = kok.AddGroup("Tutarlar");
        var ara = tutarGrubu.AddItem("Ara Toplam", _txtAraToplam);
        var kdv = tutarGrubu.AddItem("KDV Tutarı", _txtKdv, ara, InsertType.Right);
        var genel = tutarGrubu.AddItem("Genel Toplam *", _txtGenelToplam, kdv, InsertType.Right);
        var ipucu = new LabelControl
        {
            Text = "Herhangi ikisini yazın, üçüncüsü otomatik hesaplanır.\n" +
                   "Hesaplanan kutu italik görünür. Üçünü de yazarsanız program kontrol eder.",
            AutoSizeMode = LabelAutoSizeMode.Vertical
        };
        ipucu.Appearance.ForeColor = DevExpress.LookAndFeel.DXSkinColors.ForeColors.DisabledText;
        ipucu.Appearance.Options.UseForeColor = true;
        var ipucuItem = tutarGrubu.AddItem(string.Empty, ipucu, genel, InsertType.Right);
        Etiketsiz(ipucuItem);
        ipucuItem.SizeConstraintsType = SizeConstraintsType.Custom;
        ipucuItem.MinSize = new Size(260, 40);
        ipucuItem.MaxSize = new Size(300, 0);
        foreach (var item in new[] { ara, kdv, genel }) item.TextLocation = DevExpress.Utils.Locations.Top;
        _txtGenelToplam.Properties.Appearance.Font = new Font("Segoe UI Semibold", 11F);
        _txtGenelToplam.Properties.Appearance.Options.UseFont = true;
        TutarKutulariniBagla();

        // --- Sekmeler: Kalemler / Kontrol Sonuçları / Notlar ---
        // TabbedControlGroup: aynı alanı birden fazla içerik için sekmelerle paylaşır; pencere kalabalıklaşmaz.
        _sekmeler = kok.AddTabbedGroup();

        var kalemSayfasi = _sekmeler.AddTabPage("Kalemler (isteğe bağlı)");
        Esnek(kalemSayfasi.AddItem(string.Empty, _gridKalemler), 160);
        var btnKalemdenHesapla = Arayuz.Buton("Toplamları kalemlerden hesapla", Ikonlar.Yenile,
            (_, _) => KalemlerdenHesapla());
        SabitGenislik(kalemSayfasi.AddItem(string.Empty, btnKalemdenHesapla), 260);

        _sonucSayfasi = _sekmeler.AddTabPage("Kontrol Sonuçları");
        Esnek(_sonucSayfasi.AddItem(string.Empty, _gridSonuclar), 160);

        var notSayfasi = _sekmeler.AddTabPage("Notlar");
        Esnek(notSayfasi.AddItem(string.Empty, _txtNotlar), 160);

        _sekmeler.SelectedTabPage = _sonucSayfasi;

        // --- Alt butonlar ---
        var btnKontrol = Arayuz.Buton("Kontrol Et", Ikonlar.Uyari, async (_, _) => await KontrolEtAsync());
        var btnKaydet = Arayuz.AnaButon("Onayla ve Kaydet", Ikonlar.Kaydet, async (_, _) => await KaydetAsync());
        var btnIptal = Arayuz.Buton("İptal", Ikonlar.Iptal, (_, _) => Close());
        var butonlar = Arayuz.Serit(btnKaydet, btnKontrol, btnIptal);
        butonlar.Dock = DockStyle.Bottom;
        butonlar.Padding = new System.Windows.Forms.Padding(10, 6, 10, 6);

        Controls.Add(yerlesim);
        Controls.Add(butonlar);
        CancelButton = btnIptal;
    }

    private static void Etiketsiz(LayoutControlItem item) => item.TextVisible = false;

    // ================================================================== Tutar kutuları
    // "Herhangi ikisini yaz, üçüncüsü hesaplansın" mantığı TutarTamamlayici sınıfında;
    // burada yalnızca ekran kutularıyla o sınıf arasında bağlantı kuruluyor.
    private readonly TutarTamamlayici _tutarlar = new();
    private bool _tutarYaziliyor;   // Kodla değer yazarken olayların "kullanıcı yazdı" sanılmaması için.

    private Dictionary<TutarAlani, CalcEdit> TutarKutulari => new()
    {
        [TutarAlani.AraToplam] = _txtAraToplam,
        [TutarAlani.Kdv] = _txtKdv,
        [TutarAlani.GenelToplam] = _txtGenelToplam
    };

    private void TutarKutulariniBagla()
    {
        foreach (var (alan, kutu) in TutarKutulari)
        {
            kutu.EditValueChanged += (_, _) =>
            {
                if (_tutarYaziliyor) return;
                _tutarlar.KullaniciDegistirdi(alan, kutu.Value);
                EksikTutariHesapla();
            };
        }
        TutarGorunumunuGuncelle();
    }

    private void EksikTutariHesapla()
    {
        if (_tutarlar.Hesapla(_txtAraToplam.Value, _txtKdv.Value, _txtGenelToplam.Value) is { } sonuc)
            TutarlariYaz(() => TutarKutulari[sonuc.Alan].EditValue = sonuc.Deger);
        TutarGorunumunuGuncelle();
    }

    /// <summary>Kutulara kodla değer yazar; bu sırada "kullanıcı değiştirdi" olayı işlenmez.</summary>
    private void TutarlariYaz(Action yaz)
    {
        _tutarYaziliyor = true;
        try { yaz(); }
        finally { _tutarYaziliyor = false; }
    }

    /// <summary>Program tarafından hesaplanan kutuyu italik ve soluk gösterir.</summary>
    private void TutarGorunumunuGuncelle()
    {
        foreach (var (alan, kutu) in TutarKutulari)
        {
            var otomatik = !_tutarlar.ElleGirildiMi(alan);
            var temel = kutu.Properties.Appearance.Font;
            kutu.Properties.Appearance.Font = new Font(temel, otomatik ? FontStyle.Italic : FontStyle.Regular);
            kutu.Properties.Appearance.Options.UseFont = true;
            kutu.Properties.Appearance.ForeColor = otomatik ? Renkler.Mavi : Color.Empty;
            kutu.Properties.Appearance.Options.UseForeColor = otomatik;
            kutu.ToolTip = otomatik ? "Otomatik hesaplandı. Değiştirmek için üzerine yazabilirsiniz." : null;
        }
    }

    /// <summary>
    /// Kayıtlı fatura açılınca: tutarlar birbirini tutuyorsa genel toplam "hesaplanmış" kabul edilir
    /// (ara toplam ya da KDV değişince güncellenir); tutmuyorsa üçü de elle girilmiş sayılır.
    /// </summary>
    private void TutarDurumunuBelirle(decimal ara, decimal kdv, decimal genel)
    {
        if (genel == 0) _tutarlar.Ayarla();
        else if (Math.Abs(ara + kdv - genel) <= 0.01m) _tutarlar.Ayarla(TutarAlani.AraToplam, TutarAlani.Kdv);
        else _tutarlar.Ayarla(TutarAlani.AraToplam, TutarAlani.Kdv, TutarAlani.GenelToplam);
        TutarGorunumunuGuncelle();
    }

    /// <summary>Butonların gereğinden fazla genişlemesini engeller.</summary>
    private static void SabitGenislik(LayoutControlItem item, int genislik)
    {
        Etiketsiz(item);
        item.SizeConstraintsType = SizeConstraintsType.Custom;
        item.MinSize = new Size(genislik, 36);
        item.MaxSize = new Size(genislik, 36);
    }

    /// <summary>Liste gibi kontrollerin hem genişlikte hem yükseklikte büyüyebilmesini sağlar.</summary>
    private static void Esnek(LayoutControlItem item, int minYukseklik)
    {
        Etiketsiz(item);
        item.SizeConstraintsType = SizeConstraintsType.Custom;
        item.MinSize = new Size(200, minYukseklik);
        item.MaxSize = new Size(0, 0);   // 0 = sınır yok
    }

    // ================================================================== Veri yükleme
    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        await GuvenliCalistirAsync(async () =>
        {
            // Aynı form kapsamındaki DbContext'i kullanan sorgular sırayla (await) çalışmalı.
            _firmalar = await Servis<IFirmaService>().TumunuGetirAsync();
            _cmbFirma.Properties.DataSource = _firmalar;
            _cmbKategori.Properties.DataSource = await Servis<IKategoriService>().TumunuGetirAsync();

            if (_faturaId != 0)
            {
                _fatura = await Servis<IFaturaService>().DetayGetirAsync(_faturaId);
                FaturayiFormaAktar();
                SonuclariGoster(await Servis<IFaturaService>().DogrulaAsync(_fatura));
            }
            else if (_belge is not null)
            {
                if (_fatura.Firma is { Id: 0 } yeni)
                {
                    _onerilenFirma = yeni;
                    _firmalar.Insert(0, yeni);   // Listede Id'si 0 olan geçici satır
                }
                FaturayiFormaAktar();
                EksikTutarlariTamamla();
                if (FormuFaturayaAktar())
                    SonuclariGoster(await Servis<IFaturaService>().DogrulaAsync(_fatura));
            }
        });
    }

    /// <summary>Belgede tutarlardan yalnızca ikisi okunabildiyse üçüncüsü hesaplanır.</summary>
    private void EksikTutarlariTamamla()
    {
        var o = _belge!.Oneri;
        var okunan = new List<TutarAlani>();
        if (o.AraToplam is not null) okunan.Add(TutarAlani.AraToplam);
        if (o.KdvTutari is not null) okunan.Add(TutarAlani.Kdv);
        if (o.GenelToplam is not null) okunan.Add(TutarAlani.GenelToplam);

        // Üçü de okunduysa hiçbiri "hesaplanmış" sayılmaz; tutarlılığı doğrulama kuralı kontrol eder.
        _tutarlar.Ayarla(okunan.ToArray());
        EksikTutariHesapla();
    }

    private void FaturayiFormaAktar()
    {
        _cmbFirma.EditValue = _fatura.FirmaId > 0 || _onerilenFirma is not null ? _fatura.FirmaId : null;
        _cmbKategori.EditValue = _fatura.KategoriId;
        _txtFaturaNo.Text = _fatura.FaturaNo;
        _txtEttn.Text = _fatura.Ettn?.ToString();
        _dtFaturaTarihi.EditValue = _fatura.FaturaTarihi == default ? null : _fatura.FaturaTarihi;
        _dtSonOdeme.EditValue = _fatura.SonOdemeTarihi;
        _cmbParaBirimi.EditValue = _fatura.ParaBirimi;
        TutarlariYaz(() =>
        {
            _txtAraToplam.EditValue = _fatura.AraToplam;
            _txtKdv.EditValue = _fatura.KdvTutari;
            _txtGenelToplam.EditValue = _fatura.GenelToplam;
        });
        TutarDurumunuBelirle(_fatura.AraToplam, _fatura.KdvTutari, _fatura.GenelToplam);
        _txtNotlar.Text = _fatura.Notlar;

        _kalemler.Clear();
        foreach (var kalem in _fatura.Kalemler) _kalemler.Add(kalem);
    }

    /// <summary>Ekrandaki değerleri fatura nesnesine yazar. ETTN biçimi yanlışsa false döner.</summary>
    private bool FormuFaturayaAktar()
    {
        _hataGosterici.ClearErrors();

        if (_cmbFirma.EditValue is int firmaId && firmaId > 0)
        {
            _fatura.FirmaId = firmaId;
            _fatura.Firma = _firmalar.First(f => f.Id == firmaId);
        }
        else if (_cmbFirma.EditValue is 0 && _onerilenFirma is not null)
        {
            _fatura.FirmaId = 0;
            _fatura.Firma = _onerilenFirma;   // Fatura kaydedilirken yeni firma olarak eklenir
        }

        _fatura.KategoriId = _cmbKategori.EditValue is int kategoriId ? kategoriId : null;
        _fatura.FaturaNo = _txtFaturaNo.Text;
        _fatura.FaturaTarihi = _dtFaturaTarihi.EditValue is DateTime t ? t : default;
        _fatura.SonOdemeTarihi = _dtSonOdeme.EditValue is DateTime v ? v : null;
        _fatura.ParaBirimi = _cmbParaBirimi.Text;
        _fatura.AraToplam = _txtAraToplam.Value;
        _fatura.KdvTutari = _txtKdv.Value;
        _fatura.GenelToplam = _txtGenelToplam.Value;
        _fatura.Notlar = string.IsNullOrWhiteSpace(_txtNotlar.Text) ? null : _txtNotlar.Text.Trim();

        // Kalemler: boş satırları atla, listeden çıkarılanları faturadan da çıkar.
        _gorunumKalemler.CloseEditor();
        _gorunumKalemler.UpdateCurrentRow();
        var gecerliKalemler = _kalemler.Where(k => !string.IsNullOrWhiteSpace(k.Aciklama)).ToList();
        foreach (var eski in _fatura.Kalemler.Except(gecerliKalemler).ToList())
            _fatura.Kalemler.Remove(eski);
        foreach (var yeni in gecerliKalemler.Except(_fatura.Kalemler).ToList())
            _fatura.Kalemler.Add(yeni);

        // ETTN boş olabilir; doluysa geçerli bir GUID olmalı.
        if (string.IsNullOrWhiteSpace(_txtEttn.Text))
        {
            _fatura.Ettn = null;
        }
        else if (Guid.TryParse(_txtEttn.Text.Trim(), out var ettn))
        {
            _fatura.Ettn = ettn;
        }
        else
        {
            _hataGosterici.SetError(_txtEttn, "ETTN biçimi geçersiz. Örnek: 3f2504e0-4f89-11d3-9a0c-0305e82c3301",
                ErrorType.Critical);
            return false;
        }

        return true;
    }

    // ================================================================== İşlemler
    private void KalemlerdenHesapla()
    {
        if (!FormuFaturayaAktar()) return;
        if (_fatura.Kalemler.Count == 0)
        {
            BilgiVer("Önce en az bir kalem girin.");
            return;
        }
        _fatura.ToplamlariKalemlerdenHesapla();
        TutarlariYaz(() =>
        {
            _txtAraToplam.EditValue = _fatura.AraToplam;
            _txtKdv.EditValue = _fatura.KdvTutari;
            _txtGenelToplam.EditValue = _fatura.GenelToplam;
        });
        TutarDurumunuBelirle(_fatura.AraToplam, _fatura.KdvTutari, _fatura.GenelToplam);
    }

    private async Task KontrolEtAsync()
    {
        if (!FormuFaturayaAktar()) return;

        DogrulamaRaporu? rapor = null;
        await GuvenliCalistirAsync(async () => rapor = await Servis<IFaturaService>().DogrulaAsync(_fatura));
        if (rapor is not null) SonuclariGoster(rapor);
    }

    private async Task KaydetAsync()
    {
        if (!FormuFaturayaAktar()) return;

        DogrulamaRaporu? rapor = null;
        bool reddedildi = false;

        var basarili = await GuvenliCalistirAsync(async () =>
        {
            try
            {
                rapor = _belge is null
                    ? await Servis<IFaturaService>().KaydetAsync(_fatura)
                    : await Servis<IFaturaService>().BelgeyleKaydetAsync(_fatura, _belge);
            }
            catch (DogrulamaException ex)
            {
                // Doğrulama hatasını mesaj kutusu yerine listede ve kutuların yanında gösteriyoruz.
                rapor = ex.Rapor;
                reddedildi = true;
            }
        });

        if (rapor is not null) SonuclariGoster(rapor);
        if (!basarili) return;

        if (reddedildi)
        {
            XtraMessageBox.Show(this, "Fatura kaydedilmedi. Kırmızı ile işaretli hataları düzeltin.",
                "Kontrol Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (rapor!.UyariVarMi)
            BilgiVer("Fatura kaydedildi, ancak şu uyarılar var:\n\n" +
                     string.Join("\n", rapor.Uyarilar.Where(u => u.Seviye == UyariSeviyesi.Uyari).Select(u => "• " + u.Mesaj)));

        DialogResult = DialogResult.OK;
        Close();
    }

    private async Task YeniFirmaAsync()
    {
        using var form = new FirmaDuzenleForm(oneri: _onerilenFirma);
        if (form.ShowDialog(this) != DialogResult.OK) return;

        await GuvenliCalistirAsync(async () =>
        {
            _firmalar = await Servis<IFirmaService>().TumunuGetirAsync();
            _cmbFirma.Properties.DataSource = _firmalar;
            _cmbFirma.EditValue = form.KaydedilenFirmaId;
            _onerilenFirma = null;
        });
    }

    /// <summary>Doğrulama sonuçlarını alttaki listede ve ilgili kutuların yanında gösterir.</summary>
    private void SonuclariGoster(DogrulamaRaporu rapor)
    {
        _hataGosterici.ClearErrors();
        _sekmeler.SelectedTabPage = _sonucSayfasi;

        // Belgeden gelen faturada, okumayla ilgili notlar da aynı listede gösterilir.
        var sonuclar = rapor.Sonuclar.Concat(_belge?.Notlar ?? new()).ToList();
        if (_onerilenFirma is not null && _fatura.Firma == _onerilenFirma)
            sonuclar.Add(new DogrulamaSonucu
            {
                Seviye = UyariSeviyesi.Bilgi,
                Mesaj = $"'{_onerilenFirma.Unvan}' kayıtlı değil; fatura kaydedilince yeni firma olarak eklenecek."
            });

        var satirlar = sonuclar
            .OrderByDescending(s => s.Seviye)
            .Select(s => new SonucSatiri(s.Seviye.Ad(), s.Mesaj))
            .ToList();
        if (satirlar.Count == 0)
            satirlar.Add(new SonucSatiri("Tamam", "Tüm kontrollerden geçti."));
        _gridSonuclar.DataSource = satirlar;

        // Küçükten büyüğe: aynı kutuda birden fazla sonuç varsa en önemlisi görünsün.
        foreach (var sonuc in sonuclar.Where(s => s.AlanAdi is not null).OrderBy(s => s.Seviye))
        {
            if (!_alanKontrolleri.TryGetValue(sonuc.AlanAdi!, out var kontrol)) continue;
            var tur = sonuc.Seviye == UyariSeviyesi.Hata ? ErrorType.Critical : ErrorType.Warning;
            _hataGosterici.SetError(kontrol, sonuc.Mesaj, tur);
        }
    }

    /// <summary>Kontrol sonuçları listesinin bir satırı.</summary>
    private record SonucSatiri(string Seviye, string Mesaj);
}
