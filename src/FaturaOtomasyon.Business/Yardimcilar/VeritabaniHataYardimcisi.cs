using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace FaturaOtomasyon.Business.Yardimcilar;

/// <summary>Veritabanından gelen teknik hataları anlamlı hale getirir.</summary>
public static class VeritabaniHataYardimcisi
{
    /// <summary>
    /// Hata, benzersiz (unique) indeks ihlalinden mi kaynaklanıyor?
    /// SQL Server bu durumda 2601 veya 2627 numaralı hatayı döndürür.
    /// Kodumuz mükerrer kontrolünü zaten yapıyor; bu, kaçan bir durum için son savunma hattıdır.
    /// </summary>
    public static bool BenzersizlikIhlaliMi(DbUpdateException ex) =>
        ex.InnerException is SqlException sql && (sql.Number == 2601 || sql.Number == 2627);
}
