using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020306.DataLayers.Interfaces;
using SV22T1020306.Models.Security;


namespace SV22T1020306.DataLayers.SQLServer
{
    public class CustomerAccountRepository : IUserAccountRepository
    {
        private readonly string _connectionString;

        public CustomerAccountRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<UserAccount?> AuthorizeAsync(string userName, string password)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"SELECT CustomerID AS UserID, Email AS UserName, CustomerName AS FullName, '' AS Photo, '' AS RoleNames
                           FROM Customers 
                           WHERE Email = @Email AND Password = @Password AND IsLocked = 0";
            return await connection.QueryFirstOrDefaultAsync<UserAccount>(sql, new { Email = userName, Password = password });
        }

        public async Task<bool> ChangePasswordAsync(string userName, string password)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = "UPDATE Customers SET Password = @Password WHERE Email = @Email";
            var result = await connection.ExecuteAsync(sql, new { Email = userName, Password = password });
            return result > 0;
        }
    }
}