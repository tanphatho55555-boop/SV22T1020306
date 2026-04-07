using SV22T1020306.DataLayers.Interfaces;
using SV22T1020306.DataLayers.SQLServer;
using SV22T1020306.Models.Security;


namespace SV22T1020306.BussinessLayers
{
    public enum UserTypes { Employee, Customer }

    public static class SecurityDataService
    {
        private static readonly IUserAccountRepository employeeAccountDB;
        private static readonly IUserAccountRepository customerAccountDB;

        static SecurityDataService()
        {
            employeeAccountDB = new EmployeeAccountRepository(SV22T1020306.BussinessLayers.Configuration.ConnectionString);
            customerAccountDB = new CustomerAccountRepository(SV22T1020306.BussinessLayers.Configuration.ConnectionString);
        }

        public static async Task<UserAccount?> Authorize(UserTypes userType, string userName, string password)
        {
            if (userType == UserTypes.Employee)
                return await employeeAccountDB.AuthorizeAsync(userName, password);
            else
                return await customerAccountDB.AuthorizeAsync(userName, password);
        }

        public static async Task<bool> ChangePassword(UserTypes userType, string userName, string password)
        {
            if (userType == UserTypes.Employee)
                return await employeeAccountDB.ChangePasswordAsync(userName, password);
            else
                return await customerAccountDB.ChangePasswordAsync(userName, password);
        }
    }
}