using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020454.DataLayers.Interfaces;
using SV22T1020454.Models.Catalog;
using SV22T1020454.Models.Common;

namespace SV22T1020454.DataLayers.SQLServer
{
    public class CategoryRepository : IGenericRepository<Category>
    {
        private readonly string _connectionString;

        public CategoryRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        private async Task<int> CountAsync(string searchValue = "")
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"SELECT COUNT(*) 
                           FROM Categories 
                           WHERE (@searchValue = N'') 
                              OR (CategoryName LIKE N'%' + @searchValue + N'%')";

            return await connection.ExecuteScalarAsync<int>(sql, new
            {
                searchValue = searchValue ?? ""
            });
        }

        private async Task<List<Category>> ListDataAsync(int page = 1, int pageSize = 0, string searchValue = "")
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"SELECT * 
                           FROM Categories 
                           WHERE (@searchValue = N'') 
                              OR (CategoryName LIKE N'%' + @searchValue + N'%')
                           ORDER BY CategoryName";

            if (pageSize > 0)
            {
                sql += @" OFFSET (@page - 1) * @pageSize ROWS
                          FETCH NEXT @pageSize ROWS ONLY";
            }

            var data = await connection.QueryAsync<Category>(sql, new
            {
                page,
                pageSize,
                searchValue = searchValue ?? ""
            });

            return data.ToList();
        }

        public async Task<PagedResult<Category>> ListAsync(PaginationSearchInput input)
        {
            return new PagedResult<Category>()
            {
                Page = input.Page,
                PageSize = input.PageSize,
                RowCount = await CountAsync(input.SearchValue),
                DataItems = await ListDataAsync(input.Page, input.PageSize, input.SearchValue)
            };
        }

        public async Task<Category?> GetAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"SELECT * 
                           FROM Categories
                           WHERE CategoryID = @CategoryID";

            return await connection.QueryFirstOrDefaultAsync<Category>(sql, new
            {
                CategoryID = id
            });
        }

        public async Task<int> AddAsync(Category data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"INSERT INTO Categories(CategoryName, Description)
                           VALUES(@CategoryName, @Description);
                           SELECT CAST(SCOPE_IDENTITY() AS INT);";

            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        public async Task<bool> UpdateAsync(Category data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"UPDATE Categories
                           SET CategoryName = @CategoryName,
                               Description = @Description
                           WHERE CategoryID = @CategoryID";

            return await connection.ExecuteAsync(sql, data) > 0;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"DELETE FROM Categories
                           WHERE CategoryID = @CategoryID";

            return await connection.ExecuteAsync(sql, new
            {
                CategoryID = id
            }) > 0;
        }

        public async Task<bool> IsUsedAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"SELECT CASE 
                       WHEN EXISTS(SELECT 1 FROM Products WHERE CategoryID = @CategoryID)
                       THEN CAST(1 AS BIT) 
                       ELSE CAST(0 AS BIT) 
                   END";

            return await connection.ExecuteScalarAsync<bool>(sql, new
            {
                CategoryID = id
            });
        }
    }
}