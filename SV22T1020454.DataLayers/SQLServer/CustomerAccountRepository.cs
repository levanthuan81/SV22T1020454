using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020454.DataLayers.Interfaces;
using SV22T1020454.Models.Security;

namespace SV22T1020454.DataLayers.SQLServer
{
    /// <summary>
    /// Xử lý dữ liệu tài khoản đăng nhập của khách hàng
    /// </summary>
    public class CustomerAccountRepository : IUserAccountRepository
    {
        private readonly string _connectionString;

        public CustomerAccountRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<UserAccount?> AuthorizeAsync(string userName, string password)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"SELECT 
                        CAST(CustomerID AS NVARCHAR(50)) AS UserId,
                        Email AS UserName,
                        CustomerName AS DisplayName,
                        Email,
                        '' AS Photo,
                        N'Customer' AS RoleNames
                   FROM Customers
                   WHERE Email = @userName
                     AND Password = @password
                     AND ISNULL(IsLocked, 0) = 0";

            return await connection.QueryFirstOrDefaultAsync<UserAccount>(sql, new
            {
                userName,
                password = CryptHelper.HashMD5(password)
            });
        }

        public async Task<bool> ChangePasswordAsync(string userName, string password)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"UPDATE Customers
                   SET Password = @password
                   WHERE Email = @userName";

            int rowsAffected = await connection.ExecuteAsync(sql, new
            {
                userName,
                password = CryptHelper.HashMD5(password)
            });

            return rowsAffected > 0;
        }
    }
}