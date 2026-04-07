using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020306.DataLayers.Interfaces;
using SV22T1020306.Models.Common;
using SV22T1020306.Models.HR;


namespace SV22T1020306.DataLayers.SQLServer
{
    /// <summary>
    /// Cài đặt các phép xử lý dữ liệu cho bảng Employees (Nhân viên)
    /// </summary>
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
            string sql = @"INSERT INTO Employees (FullName, BirthDate, Address, Phone, Email, Password, Photo, IsWorking, RoleNames)
                           VALUES (@FullName, @BirthDate, @Address, @Phone, @Email, @Password, @Photo, @IsWorking, @RoleNames);
                           SELECT SCOPE_IDENTITY();";
            if (string.IsNullOrEmpty(data.Password)) data.Password = "123";
            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = "DELETE FROM Employees WHERE EmployeeID = @EmployeeID";
            var result = await connection.ExecuteAsync(sql, new { EmployeeID = id });
            return result > 0;
        }

        public async Task<Employee?> GetAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = "SELECT * FROM Employees WHERE EmployeeID = @EmployeeID";
            return await connection.QueryFirstOrDefaultAsync<Employee>(sql, new { EmployeeID = id });
        }

        public async Task<bool> IsUsedAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);
            // Kiểm tra xem nhân viên này đã từng lập đơn hàng nào chưa
            string sql = "SELECT CASE WHEN EXISTS(SELECT 1 FROM Orders WHERE EmployeeID = @EmployeeID) THEN 1 ELSE 0 END";
            return await connection.ExecuteScalarAsync<bool>(sql, new { EmployeeID = id });
        }

        public async Task<PagedResult<Employee>> ListAsync(PaginationSearchInput input)
        {
            using var connection = new SqlConnection(_connectionString);

            // Xử lý an toàn: Nếu null thì gán bằng chuỗi rỗng
            string searchValue = input.SearchValue ?? "";

            // Đảm bảo trang luôn >= 1 để phép tính ROW_NUMBER không bị âm
            int page = input.Page > 0 ? input.Page : 1;
            int pageSize = input.PageSize > 0 ? input.PageSize : 10;
            // Xử lý '%' trực tiếp trong SQL sẽ chuẩn và an toàn hơn
            string sqlData = @"SELECT * FROM (
                                    SELECT *, ROW_NUMBER() OVER (ORDER BY EmployeeID) AS RowNumber
                                    FROM Employees
                                    WHERE (@SearchValue = N'') 
                                       OR (FullName LIKE N'%' + @SearchValue + N'%') 
                                       OR (Email LIKE N'%' + @SearchValue + N'%')
                                ) AS t
                                WHERE t.RowNumber BETWEEN (@Page - 1) * @PageSize + 1 AND @Page * @PageSize;";

            string sqlCount = @"SELECT COUNT(*) FROM Employees 
                                WHERE (@SearchValue = N'') 
                                   OR (FullName LIKE N'%' + @SearchValue + N'%') 
                                   OR (Email LIKE N'%' + @SearchValue + N'%');";

            var data = await connection.QueryAsync<Employee>(sqlData, new { SearchValue = searchValue, Page = page, PageSize = pageSize });
            var count = await connection.ExecuteScalarAsync<int>(sqlCount, new { SearchValue = searchValue });

            return new PagedResult<Employee>
            {
                DataItems = data.ToList(),
                Page = page,
                PageSize = pageSize,
                RowCount = count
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
                               IsWorking = @IsWorking, 
                               RoleNames = @RoleNames
                           WHERE EmployeeID = @EmployeeID";
            var result = await connection.ExecuteAsync(sql, data);
            return result > 0;
        }

        public async Task<bool> ValidateEmailAsync(string email, int id = 0)
        {
            using var connection = new SqlConnection(_connectionString);

            // Sửa lại: Trả về 1 (True) nếu KHÔNG tồn tại đứa thứ 2 trùng email
            string sql = @"SELECT CASE 
                        WHEN NOT EXISTS(SELECT 1 FROM Employees WHERE Email = @Email AND EmployeeID != @EmployeeID) 
                        THEN 1 
                        ELSE 0 
                   END";

            return await connection.ExecuteScalarAsync<bool>(sql, new
            {
                Email = email,
                EmployeeID = id
            });
        }
    }
}
