using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020306.DataLayers.Interfaces;
using SV22T1020306.Models.Security;


namespace SV22T1020306.DataLayers.SQLServer
{
    public class EmployeeAccountRepository : IUserAccountRepository
    {
        private readonly string _connectionString;

        public EmployeeAccountRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<UserAccount?> AuthorizeAsync(string userName, string password)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"SELECT EmployeeID AS UserID, Email AS UserName, FullName, Photo, RoleNames
                           FROM Employees 
                           WHERE Email = @Email AND Password = @Password AND IsWorking = 1";
            return await connection.QueryFirstOrDefaultAsync<UserAccount>(sql, new { Email = userName, Password = password });
        }

        public async Task<bool> ChangePasswordAsync(string userName, string password)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = "UPDATE Employees SET Password = @Password WHERE Email = @Email";
            var result = await connection.ExecuteAsync(sql, new { Email = userName, Password = password });
            return result > 0;
        }
        public List<string> GetUserRoles(string userName)
        {
            using var connection = new SqlConnection(_connectionString);
            {
                // Tìm RoleName của nhân viên dựa vào Email
                var sql = @"SELECT RoleNames 
                            FROM Employees
                            WHERE EmployeeID = (SELECT EmployeeID FROM Employees WHERE Email = @Email)";

                var result = connection.Query<string>(sql, new { Email = userName }, commandType: System.Data.CommandType.Text);
                return result.ToList();
            }
        }

        public bool UpdateUserRoles(string userName, List<string> roles)
        {
            using var connection = new SqlConnection(_connectionString);
            {
                connection.Open();
                using (var transaction = connection.BeginTransaction())
                {
                    try
                    {
                        // 1. Tìm EmployeeID
                        var empIdSql = "SELECT EmployeeID FROM Employees WHERE Email = @Email";
                        int empId = connection.ExecuteScalar<int>(empIdSql, new { Email = userName }, transaction);

                        if (empId > 0)
                        {
                            // 2. Xóa sạch quyền cũ
                            var deleteSql = "DELETE FROM EmployeeRoles WHERE EmployeeID = @EmployeeID";
                            connection.Execute(deleteSql, new { EmployeeID = empId }, transaction);
                            // 3. Insert các quyền mới được tick
                            if (roles != null && roles.Count > 0)
                            {
                                var insertSql = "INSERT INTO RoleNames (EmployeeID, RoleNames) VALUES (@EmployeeID, @RoleNames)";
                                foreach (var role in roles)
                                {
                                    connection.Execute(insertSql, new { EmployeeID = empId, RoleName = role }, transaction);
                                }
                            }
                        }
                        transaction.Commit();
                        return true;
                    }
                    catch
                    {
                        transaction.Rollback();
                        return false;
                    }
                }
            }
        }
    }
}