using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020454.DataLayers.Interfaces;
using SV22T1020454.Models.Security;

namespace SV22T1020454.DataLayers.SQLServer
{
    /// <summary>
    /// Xử lý dữ liệu tài khoản đăng nhập của nhân viên
    /// </summary>
    public class EmployeeAccountRepository : IUserAccountRepository
    {
        private readonly string _connectionString;

        public EmployeeAccountRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<UserAccount?> AuthorizeAsync(string userName, string password)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"SELECT 
                        CAST(EmployeeID AS NVARCHAR(50)) AS UserId,
                        Email AS UserName,
                        FullName AS DisplayName,
                        Email,
                        ISNULL(Photo, '') AS Photo,
                        ISNULL(RoleNames, '') AS RoleNames
                   FROM Employees
                   WHERE Email = @userName
                     AND Password = @password
                     AND ISNULL(IsWorking, 1) = 1";

            return await connection.QueryFirstOrDefaultAsync<UserAccount>(sql, new
            {
                userName,
                password = CryptHelper.HashMD5(password)
            });
        }

        public async Task<bool> ChangePasswordAsync(string userName, string password)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"UPDATE Employees
                   SET Password = @password
                   WHERE Email = @userName";

            int rowsAffected = await connection.ExecuteAsync(sql, new
            {
                userName,
                password = CryptHelper.HashMD5(password)
            });

            return rowsAffected > 0;
        }

        public async Task<bool> ChangeRoleAsync(int employeeID, string roleNames)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"UPDATE Employees
                   SET RoleNames = @roleNames
                   WHERE EmployeeID = @employeeID";

            int rowsAffected = await connection.ExecuteAsync(sql, new
            {
                employeeID,
                roleNames
            });

            return rowsAffected > 0;
        }
    }
}