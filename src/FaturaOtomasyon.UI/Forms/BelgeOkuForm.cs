using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using FaturaOtomasyon.Business.BelgeIsleme;
using FaturaOtomasyon.Business.Services;
using FaturaOtomasyon.Entities.DTOs;
using FaturaOtomasyon.UI.Base;
using FaturaOtomasyon.UI.Kontroller;
using FaturaOtomasyon.UI.Yardimcilar;

namespace FaturaOtomasyon.UI.Forms;

/// <summary>
/// Belgeden fatura ekleme ekranı. Akış:
///   1. Kullanıcı bir PDF / JPG / PNG seçer veya sürükler; metin çıkarılır (PDF metni ya da OCR).
///   2. Metin yapay zekâya gönderilir; firma, tarih, tutar gibi alanlar ayrılır.
///   3. Dolu fatura formu açılır; kullanıcı kontrol edip "Onayla ve Kaydet" der.
/// </summary>
public class BelgeOkuForm : BaseForm
{
    private const string DosyaFiltresi = "Fatura belgeleri (*.pdf;*.jpg;*.jpeg;*.png)|*.pdf;*.jpg;*.jpeg;*.png";

    private readonly OzetKarti _kartYontem = new("Yöntem", Ikonlar.Belge, Renkler.Mavi);
    private readonly OzetKarti _kartSayfa = new("Belge", Ikonlar.FaturaListesi, Renkler.Mor);
    private readonly OzetKarti _kartYapayZeka = new("Yapay Zekâ", Ikonlar.Sure, Renkler.Turuncu);
    private readonly OzetKarti _kartGuven = new("Okuma Güveni", Ikonlar.Onay, Renkler.Yesil);

    private readonly PictureEdit _onizleme = new() { Dock = DockStyle.Fill };
    private readonly MemoEdit _metin = new() { Dock = DockStyle.Fill };
    private readonly LabelControl _bilgi = new() { Dock = DockStyle.Bottom, AutoSizeMode = LabelAutoSizeMode.Vertical };

    private BelgeOkumaSonucu? _okuma;      // Son okunan belge
    private BelgeIslemeSonucu? _analiz;    // Son belgenin analizi (null: henüz analiz edilmedi)

    public BelgeOkuForm()
    {
        Text = "Belgeden Fatura Ekle";

        var baslik = Arayuz.SayfaBasligi("Belgeden Fatura Ekle",
            "PDF, JPG veya PNG faturayı seçin ya da bu ekrana sürükleyin; bilgiler okunur, siz kontrol edip kaydedersiniz.",
            Arayuz.AnaButon("Belge Seç", Ikonlar.DosyaAc, async (_, _) => await BelgeSecAsync()),
            Arayuz.Buton("Kontrol Et ve Kaydet", Ikonlar.Kaydet, async (_, _) => await KontrolVeKaydetAsync()),
            Arayuz.Buton("Metni Kopyala", Ikonlar.Kopyala, (_, _) => MetniKopyala()));

        // Sol: belge önizlemesi
        _onizleme.Properties.SizeMode = PictureSizeMode.Zoom;
        _onizleme.Properties.ShowMenu = false;
        _onizleme.Properties.NullText = "Belge seçilmedi.\nDosyayı buraya sürükleyip bırakabilirsiniz.";
        _onizleme.Properties.ReadOnly = true;

        // Sağ: okunan metin (eş aralıklı yazı tipi, tablo düzenini korur)
        _metin.Properties.ReadOnly = true;
        _metin.TabStop = false;        // Odak kendiliğinden buraya gelip tüm metni seçmesin
        _metin.Properties.ScrollBars = ScrollBars.Both;
        _metin.Properties.WordWrap = false;
        _metin.Properties.Appearance.Font = new Font("Consolas", 10F);
        _metin.Properties.Appearance.Options.UseFont = true;
        _metin.Properties.NullValuePrompt = "Okunan metin burada görünecek.";

        _bilgi.Padding = new Padding(4, 8, 4, 0);
        _bilgi.Appearance.ForeColor = Renkler.TuruncuYazi;
        _bilgi.Appearance.Options.UseForeColor = true;

        var bolme = new SplitContainerControl { Dock = DockStyle.Fill, SplitterPosition = 520 };
        bolme.Panel1.Controls.Add(_onizleme);
        bolme.Panel2.Controls.Add(_metin);
        bolme.Panel2.Controls.Add(_bilgi);

        Controls.Add(bolme);
        Controls.Add(Arayuz.KartSirasi(_kartYontem, _kartSayfa, _kartGuven, _kartYapayZeka));
        Controls.Add(baslik);

        KartlariTemizle();
        SurukleBirakiHazirla(this, _onizleme, _metin);
    }

    // ================================================================== Dosya seçme / sürükleme
    private async Task BelgeSecAsync()
    {
        using var dialog = new XtraOpenFileDialog { Filter = DosyaFiltresi, Title = "Fatura belgesi seçin" };
        if (dialog.ShowDialog(this) == DialogResult.OK)
            await IsleAsync(dialog.FileName);
    }

    private void SurukleBirakiHazirla(params Control[] kontroller)
    {
        foreach (var kontrol in kontroller)
        {
            kontrol.AllowDrop = true;
            kontrol.DragEnter += (_, e) =>
                e.Effect = e.Data?.GetDataPresent(DataFormats.FileDrop) == true ? DragDropEffects.Copy : DragDropEffects.None;
            kontrol.DragDrop += async (_, e) =>
            {
                if (e.Data?.GetData(DataFormats.FileDrop) is string[] { Length: > 0 } dosyalar)
                    await IsleAsync(dosyalar[0]);
            };
        }
    }

    // ================================================================== Okuma
    /// <summary>Dosyayı iş katmanına okutur; sonucu ekrana yansıtır. Bu metot dışarıdan da çağrılabilir.</summary>
    public async Task OkuAsync(string dosyaYolu)
    {
        _okuma = null;
        _analiz = null;
        KartlariTemizle();
        _metin.Text = "";
        Arayuz.ResimGoster(_onizleme, null);

        BelgeOkumaSonucu? sonuc = null;
        var basarili = await GuvenliCalistirAsync(async () =>
            sonuc = await Servis<IBelgeOkuyucu>().OkuAsync(dosyaYolu));

        if (!basarili || sonuc is null) return;
        _okuma = sonuc;
        SonucuGoster(sonuc);
    }

    /// <summary>Tüm akış: oku → analiz et → kontrol formunu aç.</summary>
    private async Task IsleAsync(string dosyaYolu)
    {
        await OkuAsync(dosyaYolu);
        if (_okuma is not null) await KontrolVeKaydetAsync();
    }

    /// <summary>Son okunan belgeyi yapay zekâya analiz ettirir; sonucu karta yazar. Dışarıdan da çağrılabilir.</summary>
    public async Task<BelgeIslemeSonucu?> AnalizEtAsync()
    {
        if (_analiz is null && _okuma is { } okuma)
        {
            _kartYapayZeka.Deger = "Analiz ediliyor…";
            _kartYapayZeka.AltYazi = "Fatura bilgileri çıkarılıyor";
            await GuvenliCalistirAsync(async () => _analiz = await Servis<IBelgeAnalizService>().AnalizEtAsync(okuma));
            AnaliziGoster();
        }
        return _analiz;
    }

    private void AnaliziGoster()
    {
        if (_analiz is not { Saglayici: { } saglayici } a)
        {
            _kartYapayZeka.Deger = "—";
            _kartYapayZeka.AltYazi = "Bilgiler çıkarılmadı";
            return;
        }
        _kartYapayZeka.Deger = a.Analizler[^1].ModelAdi is null ? "Yedek yöntem" : saglayici;
        _kartYapayZeka.AltYazi = $"{a.Oneri.BulunanAlanSayisi}/{FaturaOnerisi.TemelAlanSayisi} alan bulundu • " +
                                 $"{a.Analizler[^1].SureMs / 1000.0:0.0} sn";
    }

    private async Task KontrolVeKaydetAsync()
    {
        if (_okuma is null)
        {
            BilgiVer("Önce bir belge seçin.");
            return;
        }
        if (await AnalizEtAsync() is not { } analiz) return;

        using var form = new FaturaDuzenleForm(analiz);
        if (form.ShowDialog(this) != DialogResult.OK) return;   // Vazgeçti: belge ekranda kalır, tekrar açabilir.

        _okuma = null;
        _analiz = null;
        _metin.Text = "";
        Arayuz.ResimGoster(_onizleme, null);
        KartlariTemizle();
        if (TopLevelControl is AnaForm ana) await ana.AcikEkranlariYenileAsync();
        BilgiVer("Fatura ve belgesi kaydedildi. Fatura Listesi'nde görebilirsiniz.");
    }

    private void SonucuGoster(BelgeOkumaSonucu s)
    {
        _metin.Text = s.Metin;
        _metin.SelectionStart = 0;     // Metin tamamen seçili (mavi) görünmesin, başa gidilsin
        _metin.SelectionLength = 0;
        Arayuz.ResimGoster(_onizleme, s.OnizlemePng);

        _kartYontem.Deger = s.OcrKullanildiMi ? "OCR" : "Metin katmanı";
        _kartYontem.AltYazi = s.OcrKullanildiMi
            ? "Görüntüden yazı tanıma (Tesseract)"
            : "PDF içindeki hazır metin okundu";

        _kartSayfa.Deger = $"{s.SayfaSayisi} sayfa";
        _kartSayfa.AltYazi = $"{s.BelgeTuru.ToString().ToUpperInvariant()} • {BoyutYazisi(s.DosyaBoyutu)}";

        if (s.OcrGuveni is { } guven)
        {
            _kartGuven.Deger = $"%{guven * 100:0}";
            _kartGuven.AltYazi = guven switch
            {
                >= 0.85f => "Yüksek: metin büyük ihtimalle doğru",
                >= 0.6f => "Orta: rakamları kontrol edin",
                _ => "Düşük: belge bulanık veya eğik olabilir"
            };
        }
        else
        {
            _kartGuven.Deger = "%100";
            _kartGuven.AltYazi = "PDF'ten doğrudan okundu (hatasız)";
        }

        // Alt bilgi satırı: dosya adı, SHA-256 özeti ve varsa uyarı notları
        var satirlar = new List<string> { $"{s.DosyaAdi}   •   {s.Metin.Length:n0} karakter, {s.SureMs / 1000.0:0.0} sn   •   SHA-256: {s.DosyaHash[..16]}…" };
        satirlar.AddRange(s.Notlar.Select(n => "⚠ " + n));
        _bilgi.Text = string.Join(Environment.NewLine, satirlar);
        _bilgi.Appearance.ForeColor = s.Notlar.Count > 0 ? Renkler.TuruncuYazi : Renkler.Gri;
    }

    private void KartlariTemizle()
    {
        foreach (var kart in new[] { _kartYontem, _kartSayfa, _kartGuven, _kartYapayZeka })
        {
            kart.Deger = "—";
            kart.AltYazi = "Belge seçilmedi";
        }
        _bilgi.Text = "";
    }

    private void MetniKopyala()
    {
        if (string.IsNullOrEmpty(_metin.Text))
        {
            BilgiVer("Kopyalanacak metin yok. Önce bir belge seçin.");
            return;
        }
        Clipboard.SetText(_metin.Text);
        BilgiVer("Metin panoya kopyalandı.");
    }

    private static string BoyutYazisi(long bayt) =>
        bayt >= 1024 * 1024 ? $"{bayt / 1024.0 / 1024.0:0.0} MB" : $"{bayt / 1024.0:0} KB";
}
