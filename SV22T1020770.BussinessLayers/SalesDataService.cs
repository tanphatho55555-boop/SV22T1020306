using SV22T1020770.DataLayers.Interfaces;
using SV22T1020770.DataLayers.SQLServer;
using SV22T1020770.Models.Sales;
using SV22T1020770.Models.Common;

namespace SV22T1020770.BussinessLayers
{
    public static class SalesDataService
    {
        private static readonly IOrderRepository orderDB;

        static SalesDataService()
        {
            orderDB = new OrderRepository(Configuration.ConnectionString);
        }

        // --- Quản lý đơn hàng ---
        public static async Task<PagedResult<OrderSearchInfo>> ListOrders(OrderSearchInput input) => await orderDB.ListAsync(input);
        public static async Task<OrderViewInfo?> GetOrder(int orderID) => await orderDB.GetAsync(orderID);

        // --- Xử lý chi tiết đơn hàng (Order Details) ---
        public static async Task<List<OrderDetailViewInfo>> ListOrderDetails(int orderID) => await orderDB.ListDetailsAsync(orderID);
        public static async Task<bool> UpdateOrderDetail(OrderDetail data) => await orderDB.UpdateDetailAsync(data);
        public static async Task<bool> DeleteOrderDetail(int orderID, int productID) => await orderDB.DeleteDetailAsync(orderID, productID);
    }
}