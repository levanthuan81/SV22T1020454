using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020454.DataLayers.Interfaces;
using SV22T1020454.Models.Common;
using SV22T1020454.Models.HR;
using SV22T1020454.Models.Security;
namespace SV22T1020454.DataLayers.SQLServer

{
    public class EmployeeRepository : IEmployeeRepository
    {
        private readonly string _connectionString;

        public EmployeeRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<int> AddAsync(Employee data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"INSERT INTO Employees(FullName, BirthDate, Address, Phone, Email, Photo, IsWorking)
                           VALUES(@FullName, @BirthDate, @Address, @Phone, @Email, @Photo, @IsWorking);
                           SELECT CAST(SCOPE_IDENTITY() AS INT);";

            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"DELETE FROM Employees WHERE EmployeeID = @EmployeeID";
            int rowsAffected = await connection.ExecuteAsync(sql, new { EmployeeID = id });

            return rowsAffected > 0;
        }

        public async Task<Employee?> GetAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"SELECT * FROM Employees WHERE EmployeeID = @EmployeeID";

            return await connection.QueryFirstOrDefaultAsync<Employee>(sql, new { EmployeeID = id });
        }
       

        public async Task<PagedResult<Employee>> ListAsync(PaginationSearchInput input)
        {
            using var connection = new SqlConnection(_connectionString);

            string searchValue = input.SearchValue ?? "";

            string countSql = @"SELECT COUNT(*) 
                                FROM Employees
                                WHERE (@searchValue = N'') 
                                   OR (FullName LIKE N'%' + @searchValue + '%')";

            int totalRows = await connection.ExecuteScalarAsync<int>(countSql, new { searchValue });

            string listSql = @"SELECT * 
                               FROM Employees
                               WHERE (@searchValue = N'') 
                                  OR (FullName LIKE N'%' + @searchValue + '%')
                               ORDER BY FullName";

            if (input.PageSize > 0)
            {
                listSql += " OFFSET (@page - 1) * @pageSize ROWS FETCH NEXT @pageSize ROWS ONLY";
            }

            var data = await connection.QueryAsync<Employee>(listSql, new
            {
                page = input.Page,
                pageSize = input.PageSize,
                searchValue
            });

            return new PagedResult<Employee>
            {
                Page = input.Page,
                PageSize = input.PageSize,
                RowCount = totalRows,
                DataItems = data.ToList()
            };
        }

        public async Task<bool> UpdateAsync(Employee data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"UPDATE Employees
                           SET FullName = @FullName,
                               BirthDate = @BirthDate,
                               Address = @Address,
                               Phone = @Phone,
                               Email = @Email,
                               Photo = @Photo,
                               IsWorking = @IsWorking
                           WHERE EmployeeID = @EmployeeID";

            int rowsAffected = await connection.ExecuteAsync(sql, data);

            return rowsAffected > 0;
        }

        public async Task<bool> ValidateEmailAsync(string email, int id = 0)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"SELECT COUNT(*) 
                           FROM Employees
                           WHERE Email = @Email AND EmployeeID <> @EmployeeID";

            int count = await connection.ExecuteScalarAsync<int>(sql, new
            {
                Email = email,
                EmployeeID = id
            });

            return count == 0;
        }

        public async Task<bool> IsUsedAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"SELECT CASE 
                           WHEN EXISTS(SELECT 1 FROM Orders WHERE EmployeeID = @EmployeeID) 
                           THEN 1 ELSE 0 END";

            return await connection.ExecuteScalarAsync<bool>(sql, new { EmployeeID = id });
        }

    }
}