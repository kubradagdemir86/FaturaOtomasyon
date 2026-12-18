namespace FaturaOtomasyon.UI.Forms;

partial class AnaForm
{
    private System.ComponentModel.IContainer components = null;

    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    #region Windows Form Designer generated code

    private void InitializeComponent()
    {
        lblHosgeldin = new DevExpress.XtraEditors.LabelControl();
        SuspendLayout();
        //
        // lblHosgeldin
        //
        lblHosgeldin.Appearance.Font = new Font("Segoe UI", 16F);
        lblHosgeldin.Appearance.Options.UseFont = true;
        lblHosgeldin.Location = new Point(40, 40);
        lblHosgeldin.Name = "lblHosgeldin";
        lblHosgeldin.Text = "Fatura ve Belge İşleme Otomasyonu";
        //
        // AnaForm
        //
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(1000, 600);
        Controls.Add(lblHosgeldin);
        Name = "AnaForm";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "Fatura Otomasyonu";
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private DevExpress.XtraEditors.LabelControl lblHosgeldin;
}
