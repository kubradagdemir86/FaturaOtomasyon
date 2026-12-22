using FaturaOtomasyon.Entities.DTOs;

namespace FaturaOtomasyon.Business.Exceptions;

// ---------------------------------------------------------------------------
// Uygulamaya özel hata hiyerarşisi (KALITIM):
//
//   Exception (.NET)
//     └── FaturaOtomasyonException        → "bizim" hatalarımızın ortak atası
//           ├── KayitBulunamadiException
//           ├── IsKuraliException
//           ├── DogrulamaException
//           ├── BelgeOkumaException
//           ├── YapayZekaException
//           └── MukerrerKayitException
//
// Arayüz katmanı "catch (FaturaOtomasyonException ex)" diyerek hepsini tek yerde yakalayabilir
// ve kullanıcıya ex.Message'ı gösterebilir. Beklenmeyen hatalar (ör. bağlantı koptu) ise ayrıca ele alınır.
// ---------------------------------------------------------------------------

/// <summary>Uygulamanın tüm özel hatalarının atası. Mesajı kullanıcıya gösterilebilir.</summary>
public class FaturaOtomasyonException : Exception
{
    public FaturaOtomasyonException(string mesaj) : base(mesaj) { }
    public FaturaOtomasyonException(string mesaj, Exception icHata) : base(mesaj, icHata) { }
}

/// <summary>İstenen kayıt veritabanında yok.</summary>
public class KayitBulunamadiException : FaturaOtomasyonException
{
    public KayitBulunamadiException(string kayitTuru, int id)
        : base($"{kayitTuru} bulunamadı (Id: {id}). Kayıt silinmiş olabilir.") { }
}

/// <summary>İşlem bir iş kuralına aykırı (ör. faturası olan firmayı silmek).</summary>
public class IsKuraliException : FaturaOtomasyonException
{
    public IsKuraliException(string mesaj) : base(mesaj) { }
    public IsKuraliException(string mesaj, Exception icHata) : base(mesaj, icHata) { }
}

/// <summary>Fatura doğrulamadan geçemedi. Hangi kuralların başarısız olduğunu da taşır.</summary>
public class DogrulamaException : FaturaOtomasyonException
{
    public DogrulamaRaporu Rapor { get; }

    public DogrulamaException(DogrulamaRaporu rapor)
        : base("Fatura kaydedilemedi:" + Environment.NewLine +
               string.Join(Environment.NewLine, rapor.Hatalar.Select(h => "• " + h.Mesaj)))
    {
        Rapor = rapor;
    }

    public DogrulamaException(string mesaj) : base(mesaj)
    {
        Rapor = new DogrulamaRaporu();
    }
}

/// <summary>Belge okunamadığında (desteklenmeyen dosya, bozuk PDF, OCR kurulum sorunu vb.) fırlatılır.</summary>
public class BelgeOkumaException : FaturaOtomasyonException
{
    public BelgeOkumaException(string mesaj) : base(mesaj) { }
    public BelgeOkumaException(string mesaj, Exception icHata) : base(mesaj, icHata) { }
}

/// <summary>Yapay zekâ servisi kullanılamadığında (anahtar, kota, bağlantı...) fırlatılır; yedek yönteme geçilir.</summary>
public class YapayZekaException : FaturaOtomasyonException
{
    public YapayZekaException(string mesaj) : base(mesaj) { }
    public YapayZekaException(string mesaj, Exception icHata) : base(mesaj, icHata) { }
}

/// <summary>Aynı kayıt zaten var (veritabanındaki benzersiz indeks ihlali dahil).</summary>
public class MukerrerKayitException : FaturaOtomasyonException
{
    public MukerrerKayitException(string mesaj) : base(mesaj) { }
    public MukerrerKayitException(string mesaj, Exception icHata) : base(mesaj, icHata) { }
}
