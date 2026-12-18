using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using FaturaOtomasyon.Business.Services;
using FaturaOtomasyon.Entities.Entities;
using FaturaOtomasyon.UI.Base;
using FaturaOtomasyon.UI.Yardimcilar;

namespace FaturaOtomasyon.UI.Forms;

/// <summary>Firmaların listelendiği ve yönetildiği ekran (CRUD).</summary>
public class FirmaListesiForm : BaseForm, IYenilenebilir
{
    private readonly GridControl _grid;
    private readonly GridView _gorunum;

    public FirmaListesiForm()
    {
        Text = "Firmalar";

        (_grid, _gorunum) = Arayuz.ListeOlustur();
        Arayuz.Sutun(_gorunum, nameof(Firma.Unvan), "Ünvan", genislik: 250);
        Arayuz.Sutun(_gorunum, nameof(Firma.VergiNo), "Vergi No");
        Arayuz.Sutun(_gorunum, nameof(Firma.VergiDairesi), "Vergi Dairesi");
        Arayuz.Sutun(_gorunum, nameof(Firma.Telefon), "Telefon");
        Arayuz.Sutun(_gorunum, nameof(Firma.Eposta), "E-posta");
        Arayuz.Sutun(_gorunum, nameof(Firma.OlusturmaTarihi), "Kayıt Tarihi", "d");
        _gorunum.DoubleClick += async (_, _) => await DuzenleAsync();

        var aracCubugu = Arayuz.AracCubugu(
            Arayuz.Buton("Yeni Firma", Ikonlar.Yeni, async (_, _) => await YeniAsync()),
            Arayuz.Buton("Düzenle", Ikonlar.Duzenle, async (_, _) => await DuzenleAsync()),
            Arayuz.Buton("Sil", Ikonlar.Sil, async (_, _) => await SilAsync()),
            Arayuz.Buton("Yenile", Ikonlar.Yenile, async (_, _) => await YenileAsync()));

        // Sıra önemli: önce Fill olan grid, sonra Top olan araç çubuğu eklenir.
        Controls.Add(_grid);
        Controls.Add(aracCubugu);
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        await YenileAsync();
    }

    public async Task YenileAsync()
    {
        await GuvenliCalistirAsync(async () =>
        {
            _grid.DataSource = await Servis<IFirmaService>().TumunuGetirAsync();
        });
    }

    private Firma? SeciliFirma => _gorunum.GetFocusedRow() as Firma;

    private async Task YeniAsync()
    {
        using var form = new FirmaDuzenleForm();
        if (form.ShowDialog(this) == DialogResult.OK)
            await YenileAsync();
    }

    private async Task DuzenleAsync()
    {
        if (SeciliFirma is not { } firma) return;

        using var form = new FirmaDuzenleForm(firma.Id);
        if (form.ShowDialog(this) == DialogResult.OK)
            await YenileAsync();
    }

    private async Task SilAsync()
    {
        if (SeciliFirma is not { } firma) return;
        if (!Onayla($"'{firma.Unvan}' firması silinsin mi?")) return;

        if (await GuvenliCalistirAsync(() => Servis<IFirmaService>().SilAsync(firma.Id)))
            await YenileAsync();
    }
}
