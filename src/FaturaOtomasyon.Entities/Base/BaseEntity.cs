namespace FaturaOtomasyon.Entities.Base;

/// <summary>
/// Tüm varlıkların ortak atası.
/// "abstract" olduğu için tek başına nesnesi oluşturulamaz; sadece miras alınır.
/// Id ve tarih alanlarını her sınıfta tekrar yazmak yerine burada bir kez tanımlıyoruz (KALITIM).
/// </summary>
public abstract class BaseEntity
{
    public int Id { get; set; }

    /// <summary>Kayıt eklendiğinde AppDbContext tarafından otomatik doldurulur.</summary>
    public DateTime OlusturmaTarihi { get; set; }

    /// <summary>Kayıt güncellendiğinde AppDbContext tarafından otomatik doldurulur.</summary>
    public DateTime? GuncellemeTarihi { get; set; }
}
