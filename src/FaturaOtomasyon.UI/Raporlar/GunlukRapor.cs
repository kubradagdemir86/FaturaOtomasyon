using System.ComponentModel;
using FaturaOtomasyon.Entities.DTOs;

namespace FaturaOtomasyon.UI.Raporlar;

/// <summary>Tek bir günün faturaları ve toplamları.</summary>
[DesignerCategory("Code")]
public class GunlukRapor : RaporSablonu
{
    public GunlukRapor(FaturaRaporu veri) : base(veri, $"Günlük Fatura Raporu: {veri.Baslangic:dd MMMM yyyy, dddd}") { }

    protected override void IcerikEkle(FaturaRaporu veri)
    {
        Bolum("Özet");
        Tablo(new[] { "Para Birimi", "Fatura Sayısı", "Ara Toplam", "KDV", "Genel Toplam" }, new[] { 20f, 20, 20, 20, 20 },
            veri.Toplamlar.Select(t => new[]
                { t.ParaBirimi, t.Adet.ToString(), Para(t.AraToplam), Para(t.Kdv), Para(t.GenelToplam) }));
        FaturaListesi(veri);
    }
}
