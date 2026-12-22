using System.ComponentModel;
using DevExpress.Drawing;
using DevExpress.Drawing.Printing;
using DevExpress.XtraPrinting;
using DevExpress.XtraReports.UI;
using FaturaOtomasyon.Entities.DTOs;
using FaturaOtomasyon.UI.Yardimcilar;

namespace FaturaOtomasyon.UI.Raporlar;

/// <summary>
/// Günlük ve aylık raporun ortak iskeleti (KALITIM): sayfa ayarı, başlık, sayfa numarası, tablo çizimi.
/// Türeyen sınıflar yalnızca kendi bölümlerini ekler (ŞABLON METOT deseni: IcerikEkle).
///
/// XtraReport "bant"lardan oluşur: ReportHeader bir kez, Detail her kayıt için, PageFooter her sayfada basılır.
/// </summary>
[DesignerCategory("Code")]
public abstract class RaporSablonu : XtraReport
{
    protected const float Genislik = 1089;              // A4 yatay (1169) - kenar boşlukları (birim: 1/100 inç)
    private const float SatirYuksekligi = 24;
    private static readonly Color CizgiRengi = Color.FromArgb(222, 222, 222);
    private static readonly Color BaslikZemini = Color.FromArgb(238, 243, 252);

    private readonly ReportHeaderBand _ust = new() { HeightF = 0 };
    private float _y;                                   // Üst bölümde sıradaki boş konum

    protected RaporSablonu(FaturaRaporu veri, string baslik)
    {
        DisplayName = baslik;
        Landscape = true;
        PaperKind = DXPaperKind.A4;
        Margins = new DXMargins(40, 40, 40, 40);
        Font = new DXFont("Segoe UI", 9F);

        Bands.AddRange(new Band[] { new TopMarginBand { HeightF = 40 }, new BottomMarginBand { HeightF = 40 },
                                    _ust, new DetailBand { HeightF = 0 }, AltBilgi() });
        Yazi(baslik, 18, true, Color.Black, 34);
        Yazi($"Oluşturulma: {DateTime.Now:dd.MM.yyyy HH:mm}  •  Fatura tarihine göre  •  İptal edilenler toplama katılmaz",
            8.5f, false, Renkler.Gri, 26);

        IcerikEkle(veri);
        _ust.HeightF = _y;
    }

    protected abstract void IcerikEkle(FaturaRaporu veri);

    // ------------------------------------------------------------------ Üst bölüme ekleme
    protected void Bolum(string baslik)
    {
        _y += 10;
        Yazi(baslik, 12, true, Renkler.MaviYazi, 28);
    }

    protected void Yazi(string metin, float punto, bool kalin, Color renk, float yukseklik)
    {
        _ust.Controls.Add(new XRLabel
        {
            Text = metin, LocationF = new PointF(0, _y), SizeF = new SizeF(Genislik, yukseklik), ForeColor = renk,
            Font = new DXFont("Segoe UI", punto, kalin ? DXFontStyle.Bold : DXFontStyle.Regular)
        });
        _y += yukseklik;
    }

    /// <summary>Az satırlı özet tablo. Yanına grafik konabilsin diye genişliği verilebilir.</summary>
    protected void Tablo(string[] basliklar, float[] oranlar, IEnumerable<string[]> satirlar,
                         float genislik = Genislik, XRControl? yanindaki = null)
    {
        var tablo = TabloOlustur(genislik);
        tablo.LocationF = new PointF(0, _y);
        tablo.Rows.Add(Satir(basliklar, oranlar, genislik, baslikMi: true));
        foreach (var s in satirlar) tablo.Rows.Add(Satir(s, oranlar, genislik, baslikMi: false));
        tablo.HeightF = tablo.Rows.Count * SatirYuksekligi;
        tablo.EndInit();
        _ust.Controls.Add(tablo);

        var yukseklik = tablo.HeightF;
        if (yanindaki is not null)
        {
            yanindaki.LocationF = new PointF(genislik + 20, _y);
            yanindaki.SizeF = new SizeF(Genislik - genislik - 20, Math.Max(yukseklik, 170));
            _ust.Controls.Add(yanindaki);
            yukseklik = yanindaki.HeightF;
        }
        _y += yukseklik + 6;
    }

    // ------------------------------------------------------------------ Veri bağlı liste
    protected record Sutun(string Baslik, string Alan, float Oran, bool Sayi = false, string? Bicim = null);

    /// <summary>
    /// Kayıt sayısı belirsiz liste: satırlar veri kaynağından üretilir, sayfaya sığmazsa sonraki sayfada
    /// sütun başlıkları tekrarlanarak devam eder.
    /// </summary>
    protected void Liste<T>(string baslik, List<T> veri, string bosMesaj, params Sutun[] sutunlar)
    {
        if (veri.Count == 0)
        {
            Bolum(baslik);
            Yazi(bosMesaj, 9, false, Renkler.Gri, 24);
            return;
        }

        var oranlar = sutunlar.Select(s => s.Oran).ToArray();
        var bant = new DetailReportBand { DataSource = veri, Level = Bands.OfType<DetailReportBand>().Count() };

        var bolumBasligi = new ReportHeaderBand { HeightF = 42 };
        bolumBasligi.Controls.Add(new XRLabel
        {
            Text = baslik, LocationF = new PointF(0, 12), SizeF = new SizeF(Genislik, 28), ForeColor = Renkler.MaviYazi,
            Font = new DXFont("Segoe UI", 12, DXFontStyle.Bold)
        });

        var sutunBasligi = new GroupHeaderBand { HeightF = SatirYuksekligi, RepeatEveryPage = true };
        var baslikTablosu = TabloOlustur(Genislik);
        baslikTablosu.Rows.Add(Satir(sutunlar.Select(s => s.Baslik).ToArray(), oranlar, Genislik, true,
            sutunlar.Select(s => s.Sayi).ToArray()));
        baslikTablosu.EndInit();
        sutunBasligi.Controls.Add(baslikTablosu);

        var detay = new DetailBand { HeightF = SatirYuksekligi };
        var satirTablosu = TabloOlustur(Genislik);
        var satir = Satir(sutunlar.Select(_ => "").ToArray(), oranlar, Genislik, false, sutunlar.Select(s => s.Sayi).ToArray());
        for (int i = 0; i < sutunlar.Length; i++)
        {
            satir.Cells[i].ExpressionBindings.Add(new ExpressionBinding("BeforePrint", "Text", $"[{sutunlar[i].Alan}]"));
            if (sutunlar[i].Bicim is { } bicim) satir.Cells[i].TextFormatString = bicim;
            if (typeof(T).IsAssignableTo(typeof(RaporSatiri)))   // İptal edilen faturalar soluk görünür
                satir.Cells[i].ExpressionBindings.Add(
                    new ExpressionBinding("BeforePrint", "ForeColor", "Iif([IptalMi], 'DarkGray', 'Black')"));
        }
        satirTablosu.Rows.Add(satir);
        satirTablosu.EndInit();
        detay.Controls.Add(satirTablosu);

        bant.Bands.AddRange(new Band[] { bolumBasligi, sutunBasligi, detay });
        Bands.Add(bant);
    }

    protected void FaturaListesi(FaturaRaporu veri) =>
        Liste("Faturalar", veri.Faturalar.Select(f => new ListeSatiri(f)).ToList(), "Bu dönemde fatura yok.",
            new Sutun("Fatura No", nameof(RaporSatiri.FaturaNo), 16),
            new Sutun("Firma", nameof(RaporSatiri.Firma), 25),
            new Sutun("Kategori", nameof(RaporSatiri.Kategori), 14),
            new Sutun("Tarih", nameof(RaporSatiri.FaturaTarihi), 9, Bicim: "{0:dd.MM.yyyy}"),
            new Sutun("Son Ödeme", nameof(RaporSatiri.SonOdemeTarihi), 9, Bicim: "{0:dd.MM.yyyy}"),
            new Sutun("KDV", nameof(RaporSatiri.KdvTutari), 9, true, "{0:n2}"),
            new Sutun("Genel Toplam", nameof(RaporSatiri.GenelToplam), 11, true, "{0:n2}"),
            new Sutun("Birim", nameof(RaporSatiri.ParaBirimi), 5),
            new Sutun("Durum", nameof(ListeSatiri.DurumYazisi), 10));

    /// <summary>Rapor satırına Türkçe durum yazısını ekler. Rapor motoru alanları okuyabilsin diye "public".</summary>
    public class ListeSatiri : RaporSatiri
    {
        public ListeSatiri(RaporSatiri s)
        {
            FaturaNo = s.FaturaNo; Firma = s.Firma; Kategori = s.Kategori; FaturaTarihi = s.FaturaTarihi;
            SonOdemeTarihi = s.SonOdemeTarihi; AraToplam = s.AraToplam; KdvTutari = s.KdvTutari;
            GenelToplam = s.GenelToplam; ParaBirimi = s.ParaBirimi; Durum = s.Durum; VadesiGecti = s.VadesiGecti;
        }
        public string DurumYazisi => VadesiGecti ? "Vadesi geçti" : Durum.Ad();
    }

    // ------------------------------------------------------------------ Tablo parçaları
    private static XRTable TabloOlustur(float genislik)
    {
        var t = new XRTable { WidthF = genislik, HeightF = SatirYuksekligi };
        t.BeginInit();
        return t;
    }

    /// <summary>Sayı sütunları sağa, yazılar sola yaslanır. Verilmezse ilk sütun dışındakiler sayı kabul edilir.</summary>
    private static XRTableRow Satir(string[] degerler, float[] oranlar, float genislik, bool baslikMi, bool[]? sayilar = null)
    {
        var satir = new XRTableRow { HeightF = SatirYuksekligi };
        for (int i = 0; i < degerler.Length; i++)
        {
            var sayi = sayilar?[i] ?? i > 0;
            satir.Cells.Add(new XRTableCell
            {
                Text = degerler[i],
                WidthF = genislik * oranlar[i] / oranlar.Sum(),
                Padding = new PaddingInfo(6, 6, 3, 3),
                TextAlignment = sayi ? TextAlignment.MiddleRight : TextAlignment.MiddleLeft,
                Font = new DXFont("Segoe UI", 8.5F, baslikMi ? DXFontStyle.Bold : DXFontStyle.Regular),
                BackColor = baslikMi ? BaslikZemini : Color.Transparent,
                Borders = BorderSide.Bottom,
                BorderColor = CizgiRengi
            });
        }
        return satir;
    }

    private static PageFooterBand AltBilgi()
    {
        var bant = new PageFooterBand { HeightF = 26 };
        bant.Controls.Add(new XRLabel
        {
            Text = "Fatura ve Belge İşleme Otomasyonu", SizeF = new SizeF(500, 20), LocationF = new PointF(0, 6), ForeColor = Renkler.Gri
        });
        bant.Controls.Add(new XRPageInfo
        {
            PageInfo = PageInfo.NumberOfTotal, TextFormatString = "Sayfa {0} / {1}", TextAlignment = TextAlignment.TopRight,
            SizeF = new SizeF(200, 20), LocationF = new PointF(Genislik - 200, 6), ForeColor = Renkler.Gri
        });
        return bant;
    }

    protected static string Para(decimal tutar) => tutar.ToString("n2");
}
