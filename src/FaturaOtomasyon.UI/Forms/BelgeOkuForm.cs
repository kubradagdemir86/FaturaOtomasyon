using System.IO;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using FaturaOtomasyon.Business.BelgeIsleme;
using FaturaOtomasyon.Entities.DTOs;
using FaturaOtomasyon.UI.Base;
using FaturaOtomasyon.UI.Kontroller;
using FaturaOtomasyon.UI.Yardimcilar;

namespace FaturaOtomasyon.UI.Forms;

/// <summary>
/// Belge okuma (OCR) ekranı — Aşama 5.
/// Kullanıcı bir PDF / JPG / PNG seçer veya sürükler; program metni çıkarır ve
/// solda belgenin görüntüsünü, sağda okunan metni gösterir.
/// Sonraki aşamada bu metin yapay zekâya gönderilip fatura alanları otomatik doldurulacak.
/// </summary>
public class BelgeOkuForm : BaseForm
{
    private const string DosyaFiltresi = "Fatura belgeleri (*.pdf;*.jpg;*.jpeg;*.png)|*.pdf;*.jpg;*.jpeg;*.png";

    private readonly OzetKarti _kartYontem = new("Yöntem", Ikonlar.Belge, Renkler.Mavi);
    private readonly OzetKarti _kartSayfa = new("Belge", Ikonlar.FaturaListesi, Renkler.Mor);
    private readonly OzetKarti _kartSure = new("Süre", Ikonlar.Sure, Renkler.Turuncu);
    private readonly OzetKarti _kartGuven = new("Okuma Güveni", Ikonlar.Onay, Renkler.Yesil);

    private readonly PictureEdit _onizleme = new() { Dock = DockStyle.Fill };
    private readonly MemoEdit _metin = new() { Dock = DockStyle.Fill };
    private readonly LabelControl _bilgi = new() { Dock = DockStyle.Bottom, AutoSizeMode = LabelAutoSizeMode.Vertical };

    public BelgeOkuForm()
    {
        Text = "Belge Okuma";

        var baslik = Arayuz.SayfaBasligi("Belge Okuma (OCR)",
            "PDF, JPG veya PNG faturayı seçin ya da bu ekrana sürükleyin; program içindeki metni çıkarır.",
            Arayuz.AnaButon("Belge Seç", Ikonlar.DosyaAc, async (_, _) => await BelgeSecAsync()),
            Arayuz.Buton("Metni Kopyala", Ikonlar.Kopyala, (_, _) => MetniKopyala()));

        // Sol: belge önizlemesi
        _onizleme.Properties.SizeMode = PictureSizeMode.Zoom;
        _onizleme.Properties.ShowMenu = false;
        _onizleme.Properties.NullText = "Belge seçilmedi.\nDosyayı buraya sürükleyip bırakabilirsiniz.";
        _onizleme.Properties.ReadOnly = true;

        // Sağ: okunan metin (eş aralıklı yazı tipi, tablo düzenini korur)
        _metin.Properties.ReadOnly = true;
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
        Controls.Add(Arayuz.KartSirasi(_kartYontem, _kartSayfa, _kartSure, _kartGuven));
        Controls.Add(baslik);

        KartlariTemizle();
        SurukleBirakiHazirla(this, _onizleme, _metin);
    }

    // ================================================================== Dosya seçme / sürükleme
    private async Task BelgeSecAsync()
    {
        using var dialog = new XtraOpenFileDialog { Filter = DosyaFiltresi, Title = "Fatura belgesi seçin" };
        if (dialog.ShowDialog(this) == DialogResult.OK)
            await OkuAsync(dialog.FileName);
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
                    await OkuAsync(dosyalar[0]);
            };
        }
    }

    // ================================================================== Okuma
    /// <summary>Dosyayı iş katmanına okutur; sonucu ekrana yansıtır. Bu metot dışarıdan da çağrılabilir.</summary>
    public async Task OkuAsync(string dosyaYolu)
    {
        BelgeOkumaSonucu? sonuc = null;
        var basarili = await GuvenliCalistirAsync(async () =>
            sonuc = await Servis<IBelgeOkuyucu>().OkuAsync(dosyaYolu));

        if (basarili && sonuc is not null) SonucuGoster(sonuc);
    }

    private void SonucuGoster(BelgeOkumaSonucu s)
    {
        _metin.Text = s.Metin;
        _metin.SelectionStart = 0;     // Metin tamamen seçili (mavi) görünmesin, başa gidilsin
        _metin.SelectionLength = 0;
        OnizlemeyiGoster(s.OnizlemePng);

        _kartYontem.Deger = s.OcrKullanildiMi ? "OCR" : "Metin katmanı";
        _kartYontem.AltYazi = s.OcrKullanildiMi
            ? "Görüntüden yazı tanıma (Tesseract)"
            : "PDF içindeki hazır metin okundu";

        _kartSayfa.Deger = $"{s.SayfaSayisi} sayfa";
        _kartSayfa.AltYazi = $"{s.BelgeTuru.ToString().ToUpperInvariant()} • {BoyutYazisi(s.DosyaBoyutu)}";

        _kartSure.Deger = $"{s.SureMs / 1000.0:0.0} sn";
        _kartSure.AltYazi = $"{s.Metin.Length:n0} karakter okundu";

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
        var satirlar = new List<string> { $"{s.DosyaAdi}   •   SHA-256: {s.DosyaHash[..16]}…" };
        satirlar.AddRange(s.Notlar.Select(n => "⚠ " + n));
        _bilgi.Text = string.Join(Environment.NewLine, satirlar);
        _bilgi.Appearance.ForeColor = s.Notlar.Count > 0 ? Renkler.TuruncuYazi : Renkler.Gri;
    }

    private void OnizlemeyiGoster(byte[]? png)
    {
        var eski = _onizleme.Image;
        _onizleme.Image = null;
        eski?.Dispose();
        if (png is null) return;

        // Image.FromStream akışın açık kalmasını ister; kopyasını alıp akışı kapatıyoruz.
        using var akis = new MemoryStream(png);
        using var resim = Image.FromStream(akis);
        _onizleme.Image = new Bitmap(resim);
    }

    private void KartlariTemizle()
    {
        foreach (var kart in new[] { _kartYontem, _kartSayfa, _kartSure, _kartGuven })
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
