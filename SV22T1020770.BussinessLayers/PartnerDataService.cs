using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using SV22T1020770.Models;
using SV22T1020770.Models.Partner;
using SV22T1020770.DataLayers.Interfaces;
using SV22T1020770.DataLayers.SQLServer;
using SV22T1020770.Models.Common;

namespace SV22T1020770.BussinessLayers
{
    /// <summary>
    /// Cung cấp các chức năng xử lý dữ liệu liên quan đến đối tác của ứng dụng
    /// bao gồm: Supplier, Customer, Shipper.
    /// </summary>
    public static class PartnerDataService
    {
        private static readonly IGenericRepository<Supplier> supllierDB;
        private static readonly ICustomerRepository customerDB;
        private static readonly IGenericRepository<Shipper> shipperDB;

        /// <summary> 
        /// Constructor
        /// </summary>
        static PartnerDataService()
        {
            supllierDB = new SupplierRepository(Configuration.ConnectionString);
            customerDB = new CustomerRepository(Configuration.ConnectionString);
            shipperDB = new ShipperRepository(Configuration.ConnectionString);
        }

        /// <summary>
        /// cac chuc nang lien quan den nha cung cap
        /// </summary>
        /// <param name="input"></param>
        /// <returns></returns>
        public static async Task<PagedResult<Supplier>> Suppliers_ListAsync(PaginationSearchInput input)
        {
            return await supllierDB.ListAsync(input);
        }
        public static async Task<Supplier?> GetSupplierAsync(int supplierID)
        {
            return await supllierDB.GetAsync(supplierID);
        }
        /// <summary>
        /// them nha cung cap
        public static async Task<int> AddSupplierAsync(Supplier data)
        {
            return await supllierDB.AddAsync(data);
        }
        /// <summary>
        /// cap nhat thong tin nha cung cap
        /// </summary>
        /// <param name="data"></param>
        /// <returns></returns>
        public static async Task<bool> UpdateSupplierAsync(Supplier data)
        {
            return await supllierDB.UpdateAsync(data);
        }
        ///xoa
        public static async Task<bool> DeleteSupplierAsync(int supplierID)
        {
            if (await supllierDB.IsUsed(supplierID))
                return false;

            return await supllierDB.DeleteAsync(supplierID);
        }
        /// kiem tra xem 1 nha cung cap co mat hang lien quan khong
        public static async Task<bool> IsUsedSupplierAsync(int supplierID)
        {
            return await supllierDB.IsUsed(supplierID);
        }

        ///cac chuc nang lien quan den Customer
        public static async Task<PagedResult<Customer>> Customers_ListAsync(PaginationSearchInput input)
        {
            return await customerDB.ListAsync(input);
        }

        public static async Task<Customer?> GetCustomerAsync(int customerID)
        {
            return await customerDB.GetAsync(customerID);
        }
        /// <summary>
        /// Them khach hang moi
        /// </summary>
        /// <param name="customerID"></param>
        /// <returns></returns>
        public static async Task<int> AddCustomerAsync(Customer data)
        {
            return await customerDB.AddAsync(data);
        }
        /// <summary>
        /// cap nhat thong tin khach hang
        /// </summary>
        /// <param name="data"></param>
        /// <returns></returns>
        public static async Task<bool> UpdateCustomerAsync(Customer data)
        {
            return await customerDB.UpdateAsync(data);
        }
        /// <summary>
        /// xoa khach hang, neu khach hang do khong co don hang nao lien quan den no
        /// </summary>
        /// <param name="customerID"></param>
        /// <returns></returns>
        public static async Task<bool> DeleteCustomerAsync(int customerID)
        {
            if (await customerDB.IsUsed(customerID))
                return false;
            return await customerDB.DeleteAsync(customerID);
        }
        /// <summary>
        /// kiem tra xem khach hang co don hang nao lien quan den no khong
        /// </summary>
        /// <param name="customerID"></param>
        /// <returns></returns>
        public static async Task<bool> IsUsedCustomerAsync(int customerID)
        {
            return await customerDB.IsUsed(customerID);
        }


        /// <summary>
        /// Cac chuc nang lien quan den Shipper
        /// </summary>
        /// <param name="input"></param>
        /// <returns></returns>
        public static async Task<PagedResult<Shipper>> Shippers_ListAsync(PaginationSearchInput input)
        {
            return await shipperDB.ListAsync(input);
        }
        public static async Task<Shipper?> GetShipperAsync(int shipperID)
        {
            return await shipperDB.GetAsync(shipperID);
        }
        public static async Task<int> AddShipperAsync(Shipper data)
        {
            return await shipperDB.AddAsync(data);
        }
        public static async Task<bool> UpdateShipperAsync(Shipper data)
        {
            return await shipperDB.UpdateAsync(data);
        }
        public static async Task<bool> DeleteShipperAsync(int shipperID)
        {
            if (await shipperDB.IsUsed(shipperID))
                return false;
            return await shipperDB.DeleteAsync(shipperID);
        }
        public static async Task<bool> IsUsedShipperAsync(int shipperID)
        {
            return await shipperDB.IsUsed(shipperID);

        }
    
    }
}