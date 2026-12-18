using DevExpress.XtraBars;
using DevExpress.XtraBars.Alerter;
using DevExpress.XtraBars.Docking2010;
using DevExpress.XtraBars.Docking2010.Views.Tabbed;
using DevExpress.XtraBars.Ribbon;
using FaturaOtomasyon.Business.Services;
using FaturaOtomasyon.Entities.DTOs;
using FaturaOtomasyon.Entities.Enums;
using FaturaOtomasyon.UI.Base;
using FaturaOtomasyon.UI.Yardimcilar;
using Microsoft.Extensions.DependencyInjection;

namespace FaturaOtomasyon.UI.Forms;

/// <summary>
/// Uygulamanın ana penceresi.
///   • RibbonControl  : Office tarzı üst menü
///   • DocumentManager: Açılan ekranları sekmeler halinde gösterir (MDI)
///   • AlertControl   : Sağ altta beliren bildirimler
/// Kontroller kodla oluşturuluyor; her birinin ne işe yaradığı aşağıda açıklanmıştır.
/// </summary>
public class AnaForm : RibbonForm
{
    private readonly RibbonControl _ribbon = new();
    private readonly AlertControl _bildirim = new();
    private BarStaticItem _durumYazisi = null!;

    public AnaForm()
    {
        Text = "Fatura ve Belge İşleme Otomasyonu";
        WindowState = FormWindowState.Maximized;
        IconOptions.SvgImage = Ikonlar.Fatura;

        // Formun MDI (çok belgeli) kapsayıcı olması: alt formlar bunun içinde açılır.
        IsMdiContainer = true;

        RibbonOlustur();
        DurumCubuguOlustur();

        // DocumentManager + TabbedView: alt formları sekmeli gösterir.
        var belgeYoneticisi = new DocumentManager { MdiParent = this, View = new TabbedView() };
        _ = belgeYoneticisi; // Yalnızca oluşturulması yeterli; MdiParent ile forma bağlanır.
    }

    // ------------------------------------------------------------------ Ribbon menü
    private void RibbonOlustur()
    {
        Controls.Add(_ribbon);
        Ribbon = _ribbon;
        _ribbon.ShowApplicationButton = DevExpress.Utils.DefaultBoolean.False;

        // Sayfa 1: Faturalar
        var faturaSayfasi = new RibbonPage("Faturalar");

        var faturaGrubu = new RibbonPageGroup("Fatura İşlemleri");
        faturaGrubu.ItemLinks.Add(Buton("Fatura Listesi", Ikonlar.FaturaListesi, (_, _) => AltFormAc<FaturaListesiForm>()));
        faturaGrubu.ItemLinks.Add(Buton("Yeni Fatura (Elle)", Ikonlar.Yeni, async (_, _) => await YeniFaturaAsync()));
        faturaSayfasi.Groups.Add(faturaGrubu);

        var tanimGrubu = new RibbonPageGroup("Tanımlar");
        tanimGrubu.ItemLinks.Add(Buton("Firmalar", Ikonlar.Firma, (_, _) => AltFormAc<FirmaListesiForm>()));
        faturaSayfasi.Groups.Add(tanimGrubu);

        // Sayfa 2: Görünüm (tema seçimi)
        var gorunumSayfasi = new RibbonPage("Görünüm");
        var temaGrubu = new RibbonPageGroup("Tema");
        var temaGalerisi = new SkinRibbonGalleryBarItem();
        _ribbon.Items.Add(temaGalerisi);
        temaGrubu.ItemLinks.Add(temaGalerisi);
        gorunumSayfasi.Groups.Add(temaGrubu);

        _ribbon.Pages.Add(faturaSayfasi);
        _ribbon.Pages.Add(gorunumSayfasi);
    }

    /// <summary>Ribbon'a büyük ikonlu bir buton ekler.</summary>
    private BarButtonItem Buton(string baslik, DevExpress.Utils.Svg.SvgImage? ikon, ItemClickEventHandler tiklaninca)
    {
        var buton = new BarButtonItem(_ribbon.Manager, baslik)
        {
            RibbonStyle = RibbonItemStyles.Large
        };
        buton.ImageOptions.SvgImage = ikon;
        buton.ItemClick += tiklaninca;
        return buton;
    }

    private void DurumCubuguOlustur()
    {
        var durumCubugu = new RibbonStatusBar { Ribbon = _ribbon };
        _durumYazisi = new BarStaticItem { Caption = "Hazır" };
        _ribbon.Items.Add(_durumYazisi);
        durumCubugu.ItemLinks.Add(_durumYazisi);
        Controls.Add(durumCubugu);
        StatusBar = durumCubugu;
    }

    // ------------------------------------------------------------------ Form açma
    /// <summary>
    /// GENERICS örneği: T yerine hangi form türü verilirse onu açar.
    /// Form zaten açıksa yenisini açmaz, mevcut sekmeyi öne getirir.
    /// </summary>
    private void AltFormAc<T>() where T : Form, new()
    {
        var acikForm = MdiChildren.OfType<T>().FirstOrDefault();
        if (acikForm is not null)
        {
            acikForm.Activate();
            return;
        }

        var form = new T { MdiParent = this };
        form.Show();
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
        foreach (var ekran in MdiChildren.OfType<IYenilenebilir>())
            await ekran.YenileAsync();
    }

    // ------------------------------------------------------------------ Açılış
    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        AltFormAc<FaturaListesiForm>();
        await VadeBildirimiGosterAsync();
    }

    /// <summary>Açılışta vadesi geçmiş veya 7 gün içinde dolacak faturalar için bildirim gösterir.</summary>
    private async Task VadeBildirimiGosterAsync()
    {
        try
        {
            using var kapsam = Program.Servisler.CreateScope();
            var faturaServisi = kapsam.ServiceProvider.GetRequiredService<IFaturaService>();
            var faturalar = await faturaServisi.ListeleAsync(new FaturaFiltresi { Durum = FaturaDurumu.Onaylandi });

            var bugun = DateTime.Today;
            int gecmis = faturalar.Count(f => f.SonOdemeTarihi < bugun);
            int yaklasan = faturalar.Count(f => f.SonOdemeTarihi >= bugun && f.SonOdemeTarihi <= bugun.AddDays(7));

            _durumYazisi.Caption = $"Ödenmemiş fatura: {faturalar.Count}   •   Vadesi geçmiş: {gecmis}   •   7 gün içinde: {yaklasan}";

            if (gecmis + yaklasan > 0)
                _bildirim.Show(this, "Ödeme Hatırlatması",
                    $"{gecmis} faturanın vadesi geçti, {yaklasan} faturanın vadesi 7 gün içinde doluyor.");
        }
        catch (Exception ex)
        {
            // Bildirim gösterilemezse uygulama çalışmaya devam etmeli; sadece log'a yazıyoruz.
            HataYoneticisi.Kaydet(ex);
        }
    }
}
