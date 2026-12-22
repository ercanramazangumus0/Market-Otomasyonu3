using System.Data;
using Microsoft.Data.SqlClient;

namespace MarketOtomasyonu
{
    internal static class Db
    {
        public static string ConnStr =
            @"Server=.;Database=MarketDB;Trusted_Connection=True;TrustServerCertificate=True;";

        private static SqlCommand Komut(SqlConnection baglanti, string spAdi, SqlParameter[] parametreler)
        {
            var cmd = new SqlCommand(spAdi, baglanti);
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddRange(parametreler);
            return cmd;
        }

        public static DataTable Tablo(string spAdi, params SqlParameter[] parametreler)
        {
            using var baglanti = new SqlConnection(ConnStr);
            using var cmd = Komut(baglanti, spAdi, parametreler);
            var dt = new DataTable();
            new SqlDataAdapter(cmd).Fill(dt);
            return dt;
        }

        public static void Calistir(string spAdi, params SqlParameter[] parametreler)
        {
            using var baglanti = new SqlConnection(ConnStr);
            baglanti.Open();
            using var cmd = Komut(baglanti, spAdi, parametreler);
            cmd.ExecuteNonQuery();
        }

        public static SqlParameter P(string ad, object deger) =>
            new SqlParameter(ad, deger ?? DBNull.Value);
    }
}
