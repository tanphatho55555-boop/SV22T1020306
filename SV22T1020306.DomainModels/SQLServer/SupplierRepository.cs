using Dapper;
using Microsoft.Data.SqlClient; // Đã đổi sang Microsoft.Data
using SV22T1020306.DataLayers.Interfaces;
using SV22T1020306.Models.Common;
using SV22T1020306.Models.Partner;

namespace SV22T1020306.DataLayers.SQLServer
{
    public class SupplierRepository : IGenericRepository<Supplier>
    {
        private readonly string _connectionString;

        public SupplierRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<int> AddAsync(Supplier data)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                INSERT INTO Suppliers (SupplierName, ContactName, Province, Address, Phone, Email)
                VALUES (@SupplierName, @ContactName, @Province, @Address, @Phone, @Email);
                SELECT SCOPE_IDENTITY();";
            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = "DELETE FROM Suppliers WHERE SupplierID = @SupplierID";
            var result = await connection.ExecuteAsync(sql, new { SupplierID = id });
            return result > 0;
        }

        public async Task<Supplier?> GetAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = "SELECT * FROM Suppliers WHERE SupplierID = @SupplierID";
            return await connection.QueryFirstOrDefaultAsync<Supplier>(sql, new { SupplierID = id });
        }

        public async Task<bool> IsUsedAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = "SELECT CASE WHEN EXISTS(SELECT 1 FROM Products WHERE SupplierID = @SupplierID) THEN 1 ELSE 0 END";
            return await connection.ExecuteScalarAsync<bool>(sql, new { SupplierID = id });
        }

        public async Task<PagedResult<Supplier>> ListAsync(PaginationSearchInput input)
        {
            using var connection = new SqlConnection(_connectionString);
            string searchValue = $"%{input.SearchValue}%";

            string sqlData = @"
                SELECT * FROM (
                    SELECT *, ROW_NUMBER() OVER (ORDER BY SupplierName) AS RowNumber
                    FROM Suppliers
                    WHERE (@SearchValue = N'') OR (SupplierName LIKE @SearchValue OR ContactName LIKE @SearchValue)
                ) AS t
                WHERE t.RowNumber BETWEEN (@Page - 1) * @PageSize + 1 AND @Page * @PageSize;";

            string sqlCount = @"
                SELECT COUNT(*) FROM Suppliers 
                WHERE (@SearchValue = N'') OR (SupplierName LIKE @SearchValue OR ContactName LIKE @SearchValue);";

            var data = await connection.QueryAsync<Supplier>(sqlData, new { SearchValue = searchValue, Page = input.Page, PageSize = input.PageSize });
            var count = await connection.ExecuteScalarAsync<int>(sqlCount, new { SearchValue = searchValue });

            return new PagedResult<Supplier>
            {
                DataItems = data.ToList(),
                Page = input.Page,
                PageSize = input.PageSize,
                RowCount = count
            };
        }

        public async Task<bool> UpdateAsync(Supplier data)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                UPDATE Suppliers 
                SET SupplierName = @SupplierName, ContactName = @ContactName, 
                    Province = @Province, Address = @Address, Phone = @Phone, Email = @Email
                WHERE SupplierID = @SupplierID";
            var result = await connection.ExecuteAsync(sql, data);
            return result > 0;
        }
    }
}