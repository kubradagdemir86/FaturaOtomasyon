using DevExpress.XtraBars;
using DevExpress.XtraBars.Alerter;
using DevExpress.XtraBars.FluentDesignSystem;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraEditors;
using DevExpress.XtraSplashScreen;
using FaturaOtomasyon.Business.Services;
using FaturaOtomasyon.Entities.DTOs;
using FaturaOtomasyon.Entities.Enums;
using FaturaOtomasyon.UI.Base;
using FaturaOtomasyon.UI.Yardimcilar;
using Microsoft.Extensions.DependencyInjection;

namespace FaturaOtomasyon.UI.Forms;

/// <summary>
/// Uygulamanın ana penceresi (Windows 11 tarzı "Fluent Design").
///   • FluentDesignForm          : Modern pencere çerçevesi
///   • AccordionControl          : Solda açılıp kapanan (hamburger) menü
///   • FluentDesignFormContainer : Seçilen ekranın gösterildiği alan
///   • FluentDesignFormControl   : Başlık çubuğu (tema seçici, durum yazısı)
///   • AlertControl              : Sağ altta beliren bildirimler
/// </summary>
public class AnaForm : FluentDesignForm
{
    private readonly FluentDesignFormContainer _icerik = new() { Dock = DockStyle.Fill };
    private readonly AccordionControl _menu = new() { Dock = DockStyle.Left, Width = 250 };
    private readonly FluentDesignFormControl _baslikCubugu = new();
    private readonly AlertControl _bildirim = new();
    private readonly BarStaticItem _durumYazisi = new() { Caption = "" };

    // Açılmış ekranları saklar; menüde tekrar tıklanınca yenisi açılmaz, mevcut olan öne gelir.
    private readonly Dictionary<Type, Form> _ekranlar = new();

    public AnaForm()
    {
        Text = "Fatura ve Belge İşleme Otomasyonu";
        IconOptions.SvgImage = Ikonlar.Fatura;
        WindowState = FormWindowState.Maximized;
        MinimumSize = new Size(1200, 750);
        _icerik.Padding = new Padding(24, 12, 24, 16);

        MenuOlustur();
        BaslikCubugunuOlustur();

        // Sıra önemli: önce içerik (Fill), sonra menü (Left), en son başlık çubuğu.
        Controls.Add(_icerik);
        Controls.Add(_menu);
        Controls.Add(_baslikCubugu);

        this.ControlContainer = _icerik;
        this.NavigationControl = _menu;
        this.FluentDesignFormControl = _baslikCubugu;
    }

    // ------------------------------------------------------------------ Sol menü
    private void MenuOlustur()
    {
        _menu.ViewType = AccordionControlViewType.Standard;
        _menu.AllowItemSelection = true;

        var genelGrubu = Grup("Genel",
            Oge("Özet", Ikonlar.Ozet, () => EkranGosterAsync<OzetForm>()),
            Oge("Raporlar", Ikonlar.Rapor, () => EkranGosterAsync<RaporForm>()));

        var faturaGrubu = Grup("Faturalar",
            Oge("Fatura Listesi", Ikonlar.FaturaListesi, () => EkranGosterAsync<FaturaListesiForm>()),
            Oge("Yeni Fatura (Elle)", Ikonlar.Yeni, YeniFaturaAsync));

        var belgeGrubu = Grup("Belgeler",
            Oge("Belgeden Fatura Ekle", Ikonlar.Belge, () => EkranGosterAsync<BelgeOkuForm>()));

        var tanimGrubu = Grup("Tanımlar",
            Oge("Firmalar", Ikonlar.Firma, () => EkranGosterAsync<FirmaListesiForm>()));

        var ornekGrubu = Grup("Örnek Veriler",
            Oge("Örnek Verileri Yükle", Ikonlar.Yeni, () => OrnekVeriAsync(yukle: true)),
            Oge("Örnek Verileri Sil", Ikonlar.Sil, () => OrnekVeriAsync(yukle: false)));
        ornekGrubu.Expanded = false;   // Nadiren kullanılır; kapalı başlasın

        _menu.Elements.Add(genelGrubu);
        _menu.Elements.Add(faturaGrubu);
        _menu.Elements.Add(belgeGrubu);
        _menu.Elements.Add(tanimGrubu);
        _menu.Elements.Add(ornekGrubu);

        // Menüde bir öğeye tıklanınca, öğenin Tag'inde sakladığımız işlemi çalıştır.
        _menu.ElementClick += async (_, e) =>
        {
            if (e.Element.Tag is Func<Task> islem)
            {
                try { await islem(); }
                catch (Exception ex) { HataYoneticisi.Goster(ex, this); }
            }
        };
    }

    private static AccordionControlElement Grup(string baslik, params AccordionControlElement[] ogeler)
    {
        var grup = new AccordionControlElement { Text = baslik, Style = ElementStyle.Group, Expanded = true };
        grup.Elements.AddRange(ogeler);
        return grup;
    }

    private static AccordionControlElement Oge(string baslik, DevExpress.Utils.Svg.SvgImage? ikon, Func<Task> islem)
    {
        var oge = new AccordionControlElement { Text = baslik, Style = ElementStyle.Item, Tag = islem };
        oge.ImageOptions.SvgImage = ikon;
        return oge;
    }

    // ------------------------------------------------------------------ Başlık çubuğu
    private void BaslikCubugunuOlustur()
    {
        // Tema ve renk paleti seçicileri: kullanıcı uygulamanın görünümünü değiştirebilir.
        var tema = new SkinDropDownButtonItem();
        var palet = new SkinPaletteDropDownButtonItem();

        _baslikCubugu.Items.AddRange(new BarItem[] { _durumYazisi, tema, palet });
        _baslikCubugu.TitleItemLinks.Add(_durumYazisi);
        _baslikCubugu.TitleItemLinks.Add(tema);
        _baslikCubugu.TitleItemLinks.Add(palet);
    }

    // ------------------------------------------------------------------ Ekran yönetimi
    /// <summary>
    /// GENERICS örneği: T yerine hangi ekran türü verilirse onu içerik alanında gösterir.
    /// Ekran daha önce açıldıysa yenisini oluşturmaz, öne getirir.
    /// </summary>
    private async Task EkranGosterAsync<T>() where T : Form, new()
    {
        if (!_ekranlar.TryGetValue(typeof(T), out var ekran) || ekran.IsDisposed)
        {
            // Bir formu başka bir kontrolün içine yerleştirmek için "TopLevel = false" yapılır.
            ekran = new T
            {
                TopLevel = false,
                FormBorderStyle = FormBorderStyle.None,
                Dock = DockStyle.Fill
            };
            _icerik.Controls.Add(ekran);
            _ekranlar[typeof(T)] = ekran;
            ekran.Show();
        }

        ekran.BringToFront();

        // Her gösterimde yenile: başka ekranda yapılan değişiklik burada da görünsün.
        if (ekran is IYenilenebilir yenilenebilir)
            await yenilenebilir.YenileAsync();
    }

    /// <summary>Sunum için uydurma faturaları yükler ya da siler. Kullanıcının kendi kayıtlarına dokunmaz.</summary>
    private async Task OrnekVeriAsync(bool yukle)
    {
        var soru = yukle
            ? "Son 8 ay için uydurma faturalar ve firmalar eklenecek. Sonra tek tıkla silebilirsiniz. Devam edilsin mi?"
            : "Yalnızca örnek faturalar ve firmalar silinecek; kendi kayıtlarınız kalacak. Devam edilsin mi?";
        if (XtraMessageBox.Show(this, soru, "Örnek Veriler", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        int adet;
        var bekleme = SplashScreenManager.ShowOverlayForm(this);
        try
        {
            using var kapsam = Program.Servisler.CreateScope();
            var servis = kapsam.ServiceProvider.GetRequiredService<IOrnekVeriService>();
            adet = yukle ? await servis.YukleAsync() : await servis.SilAsync();
        }
        finally { SplashScreenManager.CloseOverlayForm(bekleme); }

        await AcikEkranlariYenileAsync();
        XtraMessageBox.Show(this, $"{adet} örnek fatura {(yukle ? "eklendi" : "silindi")}.", "Örnek Veriler",
            MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private async Task YeniFaturaAsync()
    {
        using var form = new FaturaDuzenleForm();
        if (form.ShowDialog(this) == DialogResult.OK)
            await AcikEkranlariYenileAsync();
    }

    /// <summary>Açık ekranlardan "yenilenebilir" olanların hepsine verilerini yenilemesini söyler.</summary>
    public async Task AcikEkranlariYenileAsync()
    {
        foreach (var ekran in _ekranlar.Values.OfType<IYenilenebilir>())
            await ekran.YenileAsync();
        await VadeDurumunuGuncelleAsync(bildirimGoster: false);
    }

    // ------------------------------------------------------------------ Açılış
    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        await EkranGosterAsync<FaturaListesiForm>();
        await VadeDurumunuGuncelleAsync(bildirimGoster: true);
    }

    /// <summary>Başlık çubuğundaki özeti günceller; açılışta vadesi yaklaşanlar için bildirim gösterir.</summary>
    private async Task VadeDurumunuGuncelleAsync(bool bildirimGoster)
    {
        try
        {
            using var kapsam = Program.Servisler.CreateScope();
            var faturaServisi = kapsam.ServiceProvider.GetRequiredService<IFaturaService>();
            var faturalar = await faturaServisi.ListeleAsync(new FaturaFiltresi { Durum = FaturaDurumu.Onaylandi });

            var bugun = DateTime.Today;
            int gecmis = faturalar.Count(f => f.SonOdemeTarihi < bugun);
            int yaklasan = faturalar.Count(f => f.SonOdemeTarihi >= bugun && f.SonOdemeTarihi <= bugun.AddDays(7));

            _durumYazisi.Caption = $"Vadesi geçen: {gecmis}   •   7 gün içinde: {yaklasan}";

            if (bildirimGoster && gecmis + yaklasan > 0)
                _bildirim.Show(this, "Ödeme Hatırlatması",
                    $"{gecmis} faturanın vadesi geçti, {yaklasan} faturanın vadesi 7 gün içinde doluyor.");
        }
        catch (Exception ex)
        {
            HataYoneticisi.Kaydet(ex);   // Bildirim gösterilemezse uygulama çalışmaya devam eder.
        }
    }
}
