using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020454.DataLayers.Interfaces;
using SV22T1020454.Models.Common;
using SV22T1020454.Models.Partner;

namespace SV22T1020454.DataLayers.SQLServer
{
    public class SupplierRepository : IGenericRepository<Supplier>
    {
        private readonly string _connectionString;

        public SupplierRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<PagedResult<Supplier>> ListAsync(PaginationSearchInput input)
        {
            using var connection = new SqlConnection(_connectionString);

            string searchValue = input.SearchValue ?? "";

            string countSql = @"SELECT COUNT(*) 
                                FROM Suppliers 
                                WHERE (@searchValue = N'') 
                                   OR (SupplierName LIKE N'%' + @searchValue + '%')";

            int totalRows = await connection.ExecuteScalarAsync<int>(countSql, new { searchValue });

            string listSql = @"SELECT * 
                               FROM Suppliers 
                               WHERE (@searchValue = N'') 
                                  OR (SupplierName LIKE N'%' + @searchValue + '%')
                               ORDER BY SupplierName";

            if (input.PageSize > 0)
            {
                listSql += " OFFSET (@page - 1) * @pageSize ROWS FETCH NEXT @pageSize ROWS ONLY";
            }

            var data = await connection.QueryAsync<Supplier>(listSql, new
            {
                page = input.Page,
                pageSize = input.PageSize,
                searchValue
            });

            return new PagedResult<Supplier>
            {
                DataItems = data.ToList(),
                RowCount = totalRows,
                Page = input.Page,
                PageSize = input.PageSize
            };
        }

        public async Task<Supplier?> GetAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = "SELECT * FROM Suppliers WHERE SupplierID = @id";
            return await connection.QueryFirstOrDefaultAsync<Supplier>(sql, new { id });
        }

        public async Task<int> AddAsync(Supplier data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"INSERT INTO Suppliers
                           (
                               SupplierName,
                               ContactName,
                               Province,
                               Address,
                               Phone,
                               Email
                           ) 
                           VALUES
                           (
                               @SupplierName,
                               @ContactName,
                               @Province,
                               @Address,
                               @Phone,
                               @Email
                           );
                           SELECT CAST(SCOPE_IDENTITY() as int);";

            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        public async Task<bool> UpdateAsync(Supplier data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"UPDATE Suppliers 
                           SET SupplierName = @SupplierName, 
                               ContactName = @ContactName, 
                               Province = @Province, 
                               Address = @Address, 
                               Phone = @Phone, 
                               Email = @Email
                           WHERE SupplierID = @SupplierID";

            int rowsAffected = await connection.ExecuteAsync(sql, data);
            return rowsAffected > 0;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = "DELETE FROM Suppliers WHERE SupplierID = @id";
            int rowsAffected = await connection.ExecuteAsync(sql, new { id });
            return rowsAffected > 0;
        }

        public async Task<bool> IsUsedAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"SELECT CASE 
                           WHEN EXISTS(SELECT 1 FROM Products WHERE SupplierID = @id) 
                           THEN 1 
                           ELSE 0 
                           END";

            return await connection.ExecuteScalarAsync<bool>(sql, new { id });
        }
    }
}