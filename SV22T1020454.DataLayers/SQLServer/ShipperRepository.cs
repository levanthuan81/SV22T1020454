using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020454.DataLayers.Interfaces;
using SV22T1020454.Models.Common;
using SV22T1020454.Models.Partner;

namespace SV22T1020454.DataLayers.SQLServer
{
    public class ShipperRepository : IGenericRepository<Shipper>
    {
        private readonly string _connectionString;

        public ShipperRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<PagedResult<Shipper>> ListAsync(PaginationSearchInput input)
        {
            using var connection = new SqlConnection(_connectionString);

            string searchValue = input.SearchValue ?? "";

            string countSql = @"SELECT COUNT(*) 
                                FROM Shippers 
                                WHERE (@searchValue = N'') 
                                   OR (ShipperName LIKE N'%' + @searchValue + '%')";

            int totalRows = await connection.ExecuteScalarAsync<int>(countSql, new { searchValue });

            string listSql = @"SELECT * 
                               FROM Shippers 
                               WHERE (@searchValue = N'') 
                                  OR (ShipperName LIKE N'%' + @searchValue + '%')
                               ORDER BY ShipperName";

            if (input.PageSize > 0)
            {
                listSql += " OFFSET (@page - 1) * @pageSize ROWS FETCH NEXT @pageSize ROWS ONLY";
            }

            var data = await connection.QueryAsync<Shipper>(listSql, new
            {
                page = input.Page,
                pageSize = input.PageSize,
                searchValue
            });

            return new PagedResult<Shipper>
            {
                DataItems = data.ToList(),
                RowCount = totalRows,
                Page = input.Page,
                PageSize = input.PageSize
            };
        }

        public async Task<Shipper?> GetAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = "SELECT * FROM Shippers WHERE ShipperID = @id";
            return await connection.QueryFirstOrDefaultAsync<Shipper>(sql, new { id });
        }

        public async Task<int> AddAsync(Shipper data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"INSERT INTO Shippers (ShipperName, Phone) 
                           VALUES (@ShipperName, @Phone);
                           SELECT CAST(SCOPE_IDENTITY() as int);";

            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        public async Task<bool> UpdateAsync(Shipper data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"UPDATE Shippers 
                           SET ShipperName = @ShipperName, 
                               Phone = @Phone 
                           WHERE ShipperID = @ShipperID";

            int rowsAffected = await connection.ExecuteAsync(sql, data);
            return rowsAffected > 0;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = "DELETE FROM Shippers WHERE ShipperID = @id";
            int rowsAffected = await connection.ExecuteAsync(sql, new { id });
            return rowsAffected > 0;
        }

        public async Task<bool> IsUsedAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"SELECT CASE 
                           WHEN EXISTS(SELECT 1 FROM Orders WHERE ShipperID = @id) 
                           THEN 1 
                           ELSE 0 
                           END";

            return await connection.ExecuteScalarAsync<bool>(sql, new { id });
        }
    }
}