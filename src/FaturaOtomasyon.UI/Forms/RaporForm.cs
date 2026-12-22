using System.Diagnostics;
using System.IO;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraPrinting.Preview;
using DevExpress.XtraReports.UI;
using FaturaOtomasyon.Business.Services;
using FaturaOtomasyon.UI.Base;
using FaturaOtomasyon.UI.Raporlar;
using FaturaOtomasyon.UI.Yardimcilar;

namespace FaturaOtomasyon.UI.Forms;

/// <summary>Günlük / aylık raporun seçildiği, önizlendiği, yazdırıldığı ve dosyaya kaydedildiği ekran.</summary>
public class RaporForm : BaseForm, IYenilenebilir
{
    private readonly ImageComboBoxEdit _cmbTur = new() { Width = 160 };
    private readonly DateEdit _dtDonem = new() { Width = 170 };
    private readonly DocumentViewer _onizleme = new() { Dock = DockStyle.Fill };
    private RaporSablonu? _rapor;
    private bool _yukleniyor, _tekrarGerekli, _ayarlaniyor;

    public RaporForm()
    {
        Text = "Raporlar";

        _cmbTur.Properties.Items.Add(new ImageComboBoxItem("Aylık rapor", true));
        _cmbTur.Properties.Items.Add(new ImageComboBoxItem("Günlük rapor", false));
        _cmbTur.EditValue = true;
        _dtDonem.Properties.AllowNullInput = DefaultBoolean.False;
        _dtDonem.DateTime = DateTime.Today;
        TarihKutusunuAyarla();

        _cmbTur.EditValueChanged += async (_, _) =>
        {
            TarihKutusunuAyarla();
            await YenileAsync();
        };
        _dtDonem.EditValueChanged += async (_, _) =>
        {
            if (!_ayarlaniyor) await YenileAsync();
        };

        var baslik = Arayuz.SayfaBasligi("Raporlar", "Dönemi seçin; raporu yazdırın ya da PDF / Excel olarak kaydedin.",
            Arayuz.AnaButon("PDF Kaydet", Ikonlar.Pdf, (_, _) => Kaydet("PDF Dosyası (*.pdf)|*.pdf", ".pdf", (r, yol) => r.ExportToPdf(yol))),
            Arayuz.Buton("Excel Kaydet", Ikonlar.Excel, (_, _) => Kaydet("Excel Dosyası (*.xlsx)|*.xlsx", ".xlsx", (r, yol) => r.ExportToXlsx(yol))),
            Arayuz.Buton("Yazdır", Ikonlar.Yazdir, (_, _) => Yazdir()));

        Controls.Add(_onizleme);
        Controls.Add(Arayuz.Serit(Arayuz.Etiket("Rapor:"), _cmbTur, Arayuz.Etiket("Dönem:"), _dtDonem));
        Controls.Add(baslik);
    }

    private bool AylikMi => _cmbTur.EditValue is true;

    /// <summary>Aylık raporda takvim yalnızca ay seçtirir, günlükte gün.</summary>
    private void TarihKutusunuAyarla()
    {
        _ayarlaniyor = true;
        var p = _dtDonem.Properties;
        var bicim = AylikMi ? "MMMM yyyy" : "dd MMMM yyyy";
        p.VistaCalendarViewStyle = AylikMi ? VistaCalendarViewStyle.YearView : VistaCalendarViewStyle.Default;
        p.VistaCalendarInitialViewStyle = AylikMi ? VistaCalendarInitialViewStyle.YearView : VistaCalendarInitialViewStyle.MonthView;
        p.DisplayFormat.FormatType = p.EditFormat.FormatType = FormatType.DateTime;
        p.DisplayFormat.FormatString = p.EditFormat.FormatString = bicim;
        p.MaskSettings.Configure<DevExpress.XtraEditors.Mask.MaskSettings.DateTime>(m => m.MaskExpression = bicim);
        _ayarlaniyor = false;
    }

    /// <summary>Raporu verilen döneme ayarlar (ekran dışından da kullanılabilir).</summary>
    public async Task DonemSecAsync(bool aylik, DateTime tarih)
    {
        _ayarlaniyor = true;
        _dtDonem.DateTime = tarih;
        _ayarlaniyor = false;
        if (AylikMi != aylik) _cmbTur.EditValue = aylik;   // Değişince kendiliğinden yenilenir
        else await YenileAsync();
    }

    public async Task YenileAsync()
    {
        // Hazırlanırken dönem değişirse, bitince son seçimle bir kez daha çalışır.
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
                await GuvenliCalistirAsync(RaporuHazirlaAsync);
            } while (_tekrarGerekli);
        }
        finally { _yukleniyor = false; }
    }

    private async Task RaporuHazirlaAsync()
    {
        var servis = Servis<IRaporService>();
        var tarih = _dtDonem.DateTime;

        // Çok biçimlilik: ekranın geri kalanı raporun günlük mü aylık mı olduğunu bilmez.
        RaporSablonu yeni = AylikMi
            ? new AylikRapor(await servis.AylikAsync(tarih.Year, tarih.Month))
            : new GunlukRapor(await servis.GunlukAsync(tarih));
        yeni.CreateDocument();

        var eski = _rapor;
        _rapor = yeni;
        _onizleme.DocumentSource = yeni;
        _onizleme.Zoom = 1F;
        eski?.Dispose();
    }

    private void Kaydet(string filtre, string uzanti, Action<XtraReport, string> aktar)
    {
        if (_rapor is null) return;
        var donem = _dtDonem.DateTime.ToString(AylikMi ? "yyyy-MM" : "yyyy-MM-dd");
        using var dialog = new XtraSaveFileDialog
        {
            Filter = filtre, FileName = $"{(AylikMi ? "Aylik" : "Gunluk")}_Fatura_Raporu_{donem}{uzanti}"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            aktar(_rapor, dialog.FileName);
            if (Onayla($"{Path.GetFileName(dialog.FileName)} kaydedildi. Şimdi açılsın mı?", "Rapor"))
                Process.Start(new ProcessStartInfo(dialog.FileName) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            HataYoneticisi.Goster(ex, this);
        }
    }

    private void Yazdir()
    {
        if (_rapor is null) return;
        try
        {
            using var arac = new ReportPrintTool(_rapor);
            arac.PrintDialog();
        }
        catch (Exception ex)
        {
            HataYoneticisi.Goster(ex, this);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _rapor?.Dispose();
        base.Dispose(disposing);
    }
}
