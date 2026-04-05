using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020454.DataLayers.Interfaces;
using SV22T1020454.Models.Common;
using SV22T1020454.Models.Partner;

namespace SV22T1020454.DataLayers.SQLServer
{
    public class CustomerRepository : ICustomerRepository
    {
        private readonly string _connectionString;

        public CustomerRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<PagedResult<Customer>> ListAsync(PaginationSearchInput input)
        {
            using var connection = new SqlConnection(_connectionString);

            string searchValue = input.SearchValue ?? "";

            string countSql = @"SELECT COUNT(*) 
                                FROM Customers 
                                WHERE (@searchValue = N'') 
                                   OR (CustomerName LIKE N'%' + @searchValue + '%')";

            int totalRows = await connection.ExecuteScalarAsync<int>(countSql, new { searchValue });

            string listSql = @"SELECT * 
                               FROM Customers 
                               WHERE (@searchValue = N'') 
                                  OR (CustomerName LIKE N'%' + @searchValue + '%')
                               ORDER BY CustomerName";

            if (input.PageSize > 0)
            {
                listSql += " OFFSET (@page - 1) * @pageSize ROWS FETCH NEXT @pageSize ROWS ONLY";
            }

            var data = await connection.QueryAsync<Customer>(listSql, new
            {
                page = input.Page,
                pageSize = input.PageSize,
                searchValue
            });

            return new PagedResult<Customer>
            {
                DataItems = data.ToList(),
                RowCount = totalRows,
                Page = input.Page,
                PageSize = input.PageSize
            };
        }

        public async Task<Customer?> GetAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = "SELECT * FROM Customers WHERE CustomerID = @id";
            return await connection.QueryFirstOrDefaultAsync<Customer>(sql, new { id });
        }

        public async Task<int> AddAsync(Customer data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"INSERT INTO Customers
                           (
                               CustomerName,
                               ContactName,
                               Province,
                               Address,
                               Phone,
                               Email,
                               IsLocked
                           ) 
                           VALUES
                           (
                               @CustomerName,
                               @ContactName,
                               @Province,
                               @Address,
                               @Phone,
                               @Email,
                               @IsLocked
                           );
                           SELECT CAST(SCOPE_IDENTITY() as int);";

            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        public async Task<bool> UpdateAsync(Customer data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"UPDATE Customers 
                           SET CustomerName = @CustomerName, 
                               ContactName = @ContactName, 
                               Province = @Province, 
                               Address = @Address, 
                               Phone = @Phone, 
                               Email = @Email, 
                               IsLocked = @IsLocked
                           WHERE CustomerID = @CustomerID";

            int rowsAffected = await connection.ExecuteAsync(sql, data);
            return rowsAffected > 0;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = "DELETE FROM Customers WHERE CustomerID = @id";
            int rowsAffected = await connection.ExecuteAsync(sql, new { id });
            return rowsAffected > 0;
        }

        public async Task<bool> IsUsedAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"SELECT CASE 
                           WHEN EXISTS(SELECT 1 FROM Orders WHERE CustomerID = @id) 
                           THEN 1 
                           ELSE 0 
                           END";

            return await connection.ExecuteScalarAsync<bool>(sql, new { id });
        }

        public async Task<bool> ValidateEmailAsync(string email, int id = 0)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"SELECT CASE 
                   WHEN EXISTS(SELECT 1 FROM Customers WHERE Email = @email AND CustomerID <> @id) 
                   THEN 1 
                   ELSE 0 
                   END";

            bool isEmailUsed = await connection.ExecuteScalarAsync<bool>(sql, new { email, id });
            return isEmailUsed;
        }
        /// <summary>
        /// Đăng ký toàn khoản khách hàng 
        /// </summary>
        /// <param name="data"></param>
        /// <param name="password"></param>
        /// <returns></returns>
        public async Task<int> RegisterAsync(Customer data, string password)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"
        INSERT INTO Customers
        (
            CustomerName,
            ContactName,
            Province,
            Address,
            Phone,
            Email,
            Password,
            IsLocked
        )
        VALUES
        (
            @CustomerName,
            @ContactName,
            @Province,
            @Address,
            @Phone,
            @Email,
            @Password,
            @IsLocked
        );
        SELECT CAST(SCOPE_IDENTITY() AS INT);";

            var parameters = new
            {
                data.CustomerName,
                data.ContactName,
                data.Province,
                data.Address,
                data.Phone,
                data.Email,
                Password = password,
                IsLocked = false
            };

            return await connection.ExecuteScalarAsync<int>(sql, parameters);
        }
    }
}