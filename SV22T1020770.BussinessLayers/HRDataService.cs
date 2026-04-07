using SV22T1020770.DataLayers.Interfaces;
using SV22T1020770.DataLayers.SQLServer;
using SV22T1020770.Models.HR;
using SV22T1020770.Models.Common;

namespace SV22T1020770.BussinessLayers
{
    public static class HRDataService
    {
        private static readonly IEmployeeRepository employeeDB;

        static HRDataService()
        {
            employeeDB = new EmployeeRepository(Configuration.ConnectionString);
        }

        public static async Task<PagedResult<Employee>> ListEmployees(PaginationSearchInput input) => await employeeDB.ListAsync(input);
        public static async Task<Employee?> GetEmployee(int employeeID) => await employeeDB.GetAsync(employeeID);
        public static async Task<int> AddEmployee(Employee data) => await employeeDB.AddAsync(data);
        public static async Task<bool> UpdateEmployee(Employee data) => await employeeDB.UpdateAsync(data);
        public static async Task<bool> DeleteEmployee(int employeeID)
        {
            if (await employeeDB.IsUsed(employeeID)) return false;
            return await employeeDB.DeleteAsync(employeeID);
        }
    }
}