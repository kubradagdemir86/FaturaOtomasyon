using DevExpress.LookAndFeel;
using FaturaOtomasyon.UI.Forms;

namespace FaturaOtomasyon.UI;

static class Program
{
    /// <summary>
    /// Uygulamanın giriş noktası.
    /// </summary>
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

        // DevExpress'in modern "WXI" temasını tüm formlara uygular.
        UserLookAndFeel.Default.SetSkinStyle(SkinStyle.WXI);

        Application.Run(new AnaForm());
    }
}
