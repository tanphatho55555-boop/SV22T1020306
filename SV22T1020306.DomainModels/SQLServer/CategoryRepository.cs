using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020306.DataLayers.Interfaces;
using SV22T1020306.Models.Catalog;
using SV22T1020306.Models.Common;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SV22T1020306.DataLayers.SQLServer
{
    // QUAN TRỌNG: Phải kế thừa IGenericRepository<Category> ở đây
    public class CategoryRepository : IGenericRepository<Category>, IDataDictionaryRepository<Category>
    {
        private readonly string _connectionString;

        public CategoryRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<int> AddAsync(Category data)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"INSERT INTO Categories (CategoryName, Description)
                           VALUES (@CategoryName, @Description);
                           SELECT SCOPE_IDENTITY();";
            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = "DELETE FROM Categories WHERE CategoryID = @CategoryID";
            var result = await connection.ExecuteAsync(sql, new { CategoryID = id });
            return result > 0;
        }

        public async Task<Category?> GetAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = "SELECT * FROM Categories WHERE CategoryID = @CategoryID";
            return await connection.QueryFirstOrDefaultAsync<Category>(sql, new { CategoryID = id });
        }

        public async Task<bool> IsUsedAsync(int supplierID)
        {
            // This implementation assumes "supplierID" is not relevant for categories.
            // Return false or implement logic as needed for your domain.
            return await Task.FromResult(false);
        }

        public async Task<PagedResult<Category>> ListAsync(PaginationSearchInput input)
        {
            using var connection = new SqlConnection(_connectionString);
            string searchValue = $"%{input.SearchValue}%";

            string sqlData = @"SELECT * FROM (
                                    SELECT *, ROW_NUMBER() OVER (ORDER BY CategoryName) AS RowNumber
                                    FROM Categories
                                    WHERE (@SearchValue = N'') OR (CategoryName LIKE @SearchValue)
                                ) AS t
                                WHERE t.RowNumber BETWEEN (@Page - 1) * @PageSize + 1 AND @Page * @PageSize;";

            string sqlCount = @"SELECT COUNT(*) FROM Categories 
                                WHERE (@SearchValue = N'') OR (CategoryName LIKE @SearchValue);";

            var data = await connection.QueryAsync<Category>(sqlData, new { SearchValue = searchValue, Page = input.Page, PageSize = input.PageSize });
            var count = await connection.ExecuteScalarAsync<int>(sqlCount, new { SearchValue = searchValue });

            return new PagedResult<Category>
            {
                DataItems = data.ToList(),
                Page = input.Page,
                PageSize = input.PageSize,
                RowCount = count
            };
        }

        public async Task<bool> UpdateAsync(Category data)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"UPDATE Categories 
                           SET CategoryName = @CategoryName, Description = @Description
                           WHERE CategoryID = @CategoryID";
            var result = await connection.ExecuteAsync(sql, data);
            return result > 0;
        }

        public async Task<List<Category>> ListAsync()
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = "SELECT * FROM Categories ORDER BY CategoryName";
            var data = await connection.QueryAsync<Category>(sql);
            return data.ToList();
        }
    }
}