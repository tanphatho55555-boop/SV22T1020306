using SV22T1020770.DataLayers.Interfaces;
using SV22T1020770.DataLayers.SQLServer;
using SV22T1020770.Models.Security;

namespace SV22T1020770.BussinessLayers
{
    public enum UserTypes { Employee, Customer }

    public static class SecurityDataService
    {
        private static readonly IUserAccountRepository employeeAccountDB;
        private static readonly IUserAccountRepository customerAccountDB;

        static SecurityDataService()
        {
            employeeAccountDB = new EmployeeAccountRepository(Configuration.ConnectionString);
            customerAccountDB = new CustomerAccountRepository(Configuration.ConnectionString);
        }

        public static async Task<UserAccount?> Authorize(UserTypes userType, string userName, string password)
        {
            if (userType == UserTypes.Employee)
                return await employeeAccountDB.Authorize(userName, password);
            else
                return await customerAccountDB.Authorize(userName, password);
        }

        public static async Task<bool> ChangePassword(UserTypes userType, string userName, string password)
        {
            if (userType == UserTypes.Employee)
                return await employeeAccountDB.ChangePassword(userName, password);
            else
                return await customerAccountDB.ChangePassword(userName, password);
        }
    }
}