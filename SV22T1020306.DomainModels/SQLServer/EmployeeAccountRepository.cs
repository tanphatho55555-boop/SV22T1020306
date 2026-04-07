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
    }
}