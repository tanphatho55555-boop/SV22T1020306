using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020306.DataLayers.Interfaces;
using SV22T1020306.Models.Common;
using SV22T1020306.Models.Partner;


namespace SV22T1020306.DataLayers.SQLServer
{
    public class CustomerRepository : ICustomerRepository
    {
        private readonly string _connectionString;

        public CustomerRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<int> AddAsync(Customer data)
        {
            using var connection = new SqlConnection(_connectionString);

            // Thêm Password vào danh sách cột và @Password vào danh sách giá trị
            string sql = @"
         INSERT INTO Customers (CustomerName, ContactName, Province, Address, Phone, Email, Password, IsLocked)
         VALUES (@CustomerName, @ContactName, @Province, @Address, @Phone, @Email, @Password, @IsLocked);
         SELECT SCOPE_IDENTITY();";

            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = "DELETE FROM Customers WHERE CustomerID = @CustomerID";
            var result = await connection.ExecuteAsync(sql, new { CustomerID = id });
            return result > 0;
        }

        public async Task<Customer?> GetAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = "SELECT * FROM Customers WHERE CustomerID = @CustomerID";
            return await connection.QueryFirstOrDefaultAsync<Customer>(sql, new { CustomerID = id });
        }

        public async Task<bool> IsUsedAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = "SELECT CASE WHEN EXISTS(SELECT 1 FROM Orders WHERE CustomerID = @CustomerID) THEN 1 ELSE 0 END";
            return await connection.ExecuteScalarAsync<bool>(sql, new { CustomerID = id });
        }

        public async Task<PagedResult<Customer>> ListAsync(PaginationSearchInput input)
        {
            using var connection = new SqlConnection(_connectionString);
            string searchValue = $"%{input.SearchValue}%";

            string sqlData = @"
                SELECT * FROM (
                    SELECT *, ROW_NUMBER() OVER (ORDER BY CustomerID) AS RowNumber
                    FROM Customers
                    WHERE (@SearchValue = N'') OR (CustomerName LIKE @SearchValue OR ContactName LIKE @SearchValue)
                ) AS t
                WHERE t.RowNumber BETWEEN (@Page - 1) * @PageSize + 1 AND @Page * @PageSize;";

            string sqlCount = @"
                SELECT COUNT(*) FROM Customers 
                WHERE (@SearchValue = N'') OR (CustomerName LIKE @SearchValue OR ContactName LIKE @SearchValue);";
            var data = await connection.QueryAsync<Customer>(sqlData, new { SearchValue = searchValue, Page = input.Page, PageSize = input.PageSize });
            var count = await connection.ExecuteScalarAsync<int>(sqlCount, new { SearchValue = searchValue });

            return new PagedResult<Customer> { DataItems = data.ToList(), Page = input.Page, PageSize = input.PageSize, RowCount = count };
        }

        public async Task<bool> UpdateAsync(Customer data)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                UPDATE Customers 
                SET CustomerName = @CustomerName, ContactName = @ContactName, Province = @Province, 
                    Address = @Address, Phone = @Phone, Email = @Email, IsLocked = @IsLocked
                WHERE CustomerID = @CustomerID";
            var result = await connection.ExecuteAsync(sql, data);
            return result > 0;
        }
        public async Task<bool> ChangePasswordAsync(string password, int customerID)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                UPDATE Customers 
                SET Password = @Password 
                WHERE CustomerID = @CustomerID";
            var result = await connection.ExecuteAsync(sql, new { CustomerID = customerID, Password = password });
            return result > 0;
        }
        public async Task<bool> ValidateEmailAsync(string email, int customerID = 0)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
            SELECT COUNT(*) 
            FROM Customers 
            WHERE Email = @Email AND CustomerID != @CustomerID";

            var count = await connection.ExecuteScalarAsync<int>(sql, new { Email = email, CustomerID = customerID });

            // Nếu count = 0 nghĩa là KHÔNG CÓ AI TRÙNG -> Email hợp lệ (Trả về true)
            // Nếu count > 0 nghĩa là CÓ ĐỨA TRÙNG -> Email không hợp lệ (Trả về false)
            return count == 0;
        }
    }
}