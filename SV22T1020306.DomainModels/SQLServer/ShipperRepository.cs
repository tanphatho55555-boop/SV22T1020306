using Dapper;
using Microsoft.Data.SqlClient; 
using SV22T1020306.DataLayers.Interfaces;
using SV22T1020306.Models;
using SV22T1020306.Models.Common;
using SV22T1020306.Models.Partner;

namespace SV22T1020306.DataLayers.SQLServer
{
    public class ShipperRepository : IGenericRepository<Shipper>
    {
        private readonly string _connectionString;

        public ShipperRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<int> AddAsync(Shipper data)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                INSERT INTO Shippers (ShipperName, Phone)
                VALUES (@ShipperName, @Phone);
                SELECT SCOPE_IDENTITY();";
            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = "DELETE FROM Shippers WHERE ShipperID = @ShipperID";
            var result = await connection.ExecuteAsync(sql, new { ShipperID = id });
            return result > 0;
        }

        public async Task<Shipper?> GetAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = "SELECT * FROM Shippers WHERE ShipperID = @ShipperID";
            return await connection.QueryFirstOrDefaultAsync<Shipper>(sql, new { ShipperID = id });
        }

        public async Task<bool> IsUsedAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = "SELECT CASE WHEN EXISTS(SELECT 1 FROM Orders WHERE ShipperID = @ShipperID) THEN 1 ELSE 0 END";
            return await connection.ExecuteScalarAsync<bool>(sql, new { ShipperID = id });
        }

        public async Task<PagedResult<Shipper>> ListAsync(PaginationSearchInput input)
        {
            using var connection = new SqlConnection(_connectionString);
            string searchValue = $"%{input.SearchValue}%";

            string sqlData = @"
                SELECT * FROM (
                    SELECT *, ROW_NUMBER() OVER (ORDER BY ShipperName) AS RowNumber
                    FROM Shippers
                    WHERE (@SearchValue = N'') OR (ShipperName LIKE @SearchValue)
                ) AS t
                WHERE t.RowNumber BETWEEN (@Page - 1) * @PageSize + 1 AND @Page * @PageSize;";

            string sqlCount = @"
                SELECT COUNT(*) FROM Shippers 
                WHERE (@SearchValue = N'') OR (ShipperName LIKE @SearchValue);";

            var data = await connection.QueryAsync<Shipper>(sqlData, new { SearchValue = searchValue, Page = input.Page, PageSize = input.PageSize });
            var count = await connection.ExecuteScalarAsync<int>(sqlCount, new { SearchValue = searchValue });

            // CHÚ Ý: Đổi 'Data' và 'RowCount' cho khớp với file PagedResult.cs của bạn
            return new PagedResult<Shipper>
            {
                DataItems = data.ToList(),
                Page = input.Page,
                PageSize = input.PageSize,
                RowCount = count // Hoặc TotalCount tùy bạn định nghĩa
            };
        }

        public async Task<bool> UpdateAsync(Shipper data)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                UPDATE Shippers 
                SET ShipperName = @ShipperName, Phone = @Phone
                WHERE ShipperID = @ShipperID";
            var result = await connection.ExecuteAsync(sql, data);
            return result > 0;
        }
    }
}