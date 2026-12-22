using DevExpress.XtraEditors;
using DevExpress.XtraLayout;
using FaturaOtomasyon.Business.Services;
using FaturaOtomasyon.Entities.Entities;
using FaturaOtomasyon.UI.Base;
using FaturaOtomasyon.UI.Yardimcilar;

namespace FaturaOtomasyon.UI.Forms;

/// <summary>
/// Firma ekleme / güncelleme penceresi.
/// LayoutControl: etiketleri ve kutuları otomatik hizalar, pencere büyüyünce kutular da büyür.
/// </summary>
public class FirmaDuzenleForm : BaseForm
{
    private readonly int _firmaId;
    private Firma _firma = new();

    private readonly TextEdit _txtUnvan = new();
    private readonly TextEdit _txtVergiNo = new();
    private readonly TextEdit _txtVergiDairesi = new();
    private readonly TextEdit _txtTelefon = new();
    private readonly TextEdit _txtEposta = new();
    private readonly MemoEdit _txtAdres = new();

    /// <param name="firmaId">0 ise yeni firma, değilse düzenlenecek firmanın Id'si.</param>
    /// <param name="oneri">Belgeden okunan firma bilgileri; verilirse kutular bunlarla dolu açılır.</param>
    public FirmaDuzenleForm(int firmaId = 0, Firma? oneri = null)
    {
        _firmaId = firmaId;
        Text = firmaId == 0 ? "Yeni Firma" : "Firma Düzenle";
        Size = new Size(520, 420);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;

        _txtVergiNo.Properties.MaxLength = 11;
        // Maske: kutuya sadece rakam yazılabilsin (en fazla 11 hane).
        _txtVergiNo.Properties.MaskSettings.Configure<DevExpress.XtraEditors.Mask.MaskSettings.RegExp>(
            m => m.MaskExpression = @"\d{0,11}");

        var yerlesim = new LayoutControl { Dock = DockStyle.Fill };
        yerlesim.Root.AddItem("Ünvan *", _txtUnvan);
        yerlesim.Root.AddItem("Vergi No (VKN/TCKN)", _txtVergiNo);
        yerlesim.Root.AddItem("Vergi Dairesi", _txtVergiDairesi);
        yerlesim.Root.AddItem("Telefon", _txtTelefon);
        yerlesim.Root.AddItem("E-posta", _txtEposta);
        var adres = yerlesim.Root.AddItem("Adres", _txtAdres);
        adres.SizeConstraintsType = SizeConstraintsType.Custom;
        adres.MinSize = new Size(100, 80);

        var btnKaydet = Arayuz.AnaButon("Kaydet", Ikonlar.Kaydet, async (_, _) => await KaydetAsync());
        var btnIptal = Arayuz.Buton("İptal", Ikonlar.Iptal, (_, _) => Close());
        var butonlar = Arayuz.Serit(btnKaydet, btnIptal);
        butonlar.Dock = DockStyle.Bottom;
        butonlar.Padding = new Padding(10, 6, 10, 6);

        Controls.Add(yerlesim);
        Controls.Add(butonlar);
        AcceptButton = btnKaydet;
        CancelButton = btnIptal;

        if (oneri is not null) FormaAktar(oneri);
    }

    private void FormaAktar(Firma f)
    {
        _txtUnvan.Text = f.Unvan;
        _txtVergiNo.Text = f.VergiNo;
        _txtVergiDairesi.Text = f.VergiDairesi;
        _txtTelefon.Text = f.Telefon;
        _txtEposta.Text = f.Eposta;
        _txtAdres.Text = f.Adres;
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (_firmaId == 0) return;

        await GuvenliCalistirAsync(async () =>
        {
            _firma = await Servis<IFirmaService>().GetirAsync(_firmaId);
            FormaAktar(_firma);
        });
    }

    private async Task KaydetAsync()
    {
        _firma.Unvan = _txtUnvan.Text;
        _firma.VergiNo = _txtVergiNo.Text;
        _firma.VergiDairesi = BosIseNull(_txtVergiDairesi.Text);
        _firma.Telefon = BosIseNull(_txtTelefon.Text);
        _firma.Eposta = BosIseNull(_txtEposta.Text);
        _firma.Adres = BosIseNull(_txtAdres.Text);

        if (await GuvenliCalistirAsync(() => Servis<IFirmaService>().KaydetAsync(_firma)))
        {
            DialogResult = DialogResult.OK;   // Çağıran form listeyi yenilesin
            Close();
        }
    }

    /// <summary>Kaydedilen firmanın Id'si (yeni firma eklendiğinde fatura ekranı bunu seçer).</summary>
    public int KaydedilenFirmaId => _firma.Id;

    private static string? BosIseNull(string? metin) => string.IsNullOrWhiteSpace(metin) ? null : metin.Trim();
}
