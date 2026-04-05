using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020454.DataLayers.Interfaces;
using SV22T1020454.Models.DataDictionary;

namespace SV22T1020454.DataLayers.SQLServer
{
    public class ProvinceRepository : IDataDictionaryRepository<Province>
    {
        private readonly string _connectionString;

        public ProvinceRepository(string connectionString)
        {
            _connectionString = connectionString;
        }
       
        public async Task<List<Province>> ListAsync()
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                var sql = @"SELECT ProvinceName
                            FROM Provinces
                            ORDER BY ProvinceName";

                var result = await connection.QueryAsync<Province>(sql);
                return result.ToList();
            }
        }

        public bool Exists(string provinceName)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();

                var sql = @"SELECT COUNT(*)
                            FROM Provinces
                            WHERE ProvinceName = @ProvinceName";

                return connection.ExecuteScalar<int>(
                    sql,
                    new { ProvinceName = provinceName }
                ) > 0;
            }
        }
    }
}