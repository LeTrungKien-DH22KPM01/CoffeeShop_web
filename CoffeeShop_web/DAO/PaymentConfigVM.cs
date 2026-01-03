using CoffeeShop_web.Models;
using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

namespace CoffeeShop_web.DAO
{
    public static class PaymentConfigDAO
    {
        private static string ConnStr =>
            ConfigurationManager.ConnectionStrings["CoffeeShopDBConnectionString"].ConnectionString;

        public static PaymentConfigVM Get()
        {
            using (var conn = new SqlConnection(ConnStr))
            using (var cmd = new SqlCommand(
                @"SELECT TOP 1 Id, BankCode, AccountNo, AccountName
                  FROM dbo.PaymentConfig
                  ORDER BY Id", conn))
            {
                conn.Open();
                using (var r = cmd.ExecuteReader())
                {
                    if (!r.Read()) return null;

                    return new PaymentConfigVM
                    {
                        Id = Convert.ToInt32(r["Id"]),
                        BankCode = r["BankCode"] == DBNull.Value ? "" : r["BankCode"].ToString(),
                        AccountNo = r["AccountNo"] == DBNull.Value ? "" : r["AccountNo"].ToString(),
                        AccountName = r["AccountName"] == DBNull.Value ? "" : r["AccountName"].ToString()
                    };
                }
            }
        }

        public static void Update(PaymentConfigVM model)
        {
            if (model == null) throw new ArgumentNullException(nameof(model));

            using (var conn = new SqlConnection(ConnStr))
            using (var cmd = new SqlCommand(@"
IF EXISTS (SELECT 1 FROM dbo.PaymentConfig WHERE Id = @Id)
BEGIN
    UPDATE dbo.PaymentConfig
    SET BankCode = @BankCode,
        AccountNo = @AccountNo,
        AccountName = @AccountName
    WHERE Id = @Id
END
ELSE
BEGIN
    INSERT INTO dbo.PaymentConfig(Id, BankCode, AccountNo, AccountName)
    VALUES(@Id, @BankCode, @AccountNo, @AccountName)
END
", conn))
            {
                cmd.Parameters.Add("@Id", SqlDbType.Int).Value = model.Id;

                cmd.Parameters.Add("@BankCode", SqlDbType.NVarChar, 50).Value =
                    string.IsNullOrWhiteSpace(model.BankCode) ? (object)DBNull.Value : model.BankCode;

                cmd.Parameters.Add("@AccountNo", SqlDbType.NVarChar, 50).Value =
                    string.IsNullOrWhiteSpace(model.AccountNo) ? (object)DBNull.Value : model.AccountNo;

                cmd.Parameters.Add("@AccountName", SqlDbType.NVarChar, 100).Value =
                    string.IsNullOrWhiteSpace(model.AccountName) ? (object)DBNull.Value : model.AccountName;

                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }
    }
}
