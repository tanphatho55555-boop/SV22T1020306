using Microsoft.AspNetCore.Mvc.Rendering;
using SV22T1020306.BusinessLayers;
using SV22T1020306.Models.Common;
using SV22T1020306.Models.Sales;


namespace SV22T1020306.Admin
{
    /// <summary>
    /// Lớp cung cấp các hàm tiện ích dùng cho SelectList (DropDownList)
    /// </summary>
    public static class SelectListHelper
    {
        /// <summary>
        /// Tỉnh thành
        /// </summary>
        /// <returns></returns>
        public static async Task<List<SelectListItem>> Provinces()
        {
            var list = new List<SelectListItem>()
            {
                new SelectListItem() { Value = "", Text = "-- Tỉnh/Thành phố --"}
            };
            var result = await DictionaryDataService.ListProvincesAsync();
            foreach (var item in result)
            {
                list.Add(new SelectListItem()
                {
                    Value = item.ProvinceName,
                    Text = item.ProvinceName
                });
            }
            return list;
        }

        /// <summary>
        /// Loại hàng
        /// </summary>
        /// <returns></returns>
        public static async Task<List<SelectListItem>> Categories()
        {
            var list = new List<SelectListItem>()
            {
                new SelectListItem() { Value = "0", Text = "-- Loại hàng --"}
            };
            var input = new PaginationSearchInput() { Page = 1, PageSize = 0, SearchValue = "" };
            var result = await CatalogDataService.ListCategoriesAsync(input);
            foreach (var item in result.DataItems)
            {
                list.Add(new SelectListItem()
                {
                    Value = item.CategoryID.ToString(),
                    Text = item.CategoryName
                });
            }
            return list;
        }

        /// <summary>
        /// Nhà cung cấp
        /// </summary>
        /// <returns></returns>
        public static async Task<List<SelectListItem>> Suppliers()
        {
            var list = new List<SelectListItem>()
            {
                new SelectListItem() { Value = "0", Text = "-- Nhà cung cấp --"}
            };
            var input = new PaginationSearchInput() { Page = 1, PageSize = 0, SearchValue = "" };
            var result = await PartnerDataService.ListSuppliersAsync(input);
            foreach (var item in result.DataItems)
            {
                list.Add(new SelectListItem()
                {
                    Value = item.SupplierID.ToString(),
                    Text = item.SupplierName
                });
            }
            return list;
        }

        /// <summary>
        /// Các trạng thái của đơn hàng
        /// </summary>
        /// <returns></returns>
        public static List<SelectListItem> OrderStatus()
        {
            return new List<SelectListItem>
            {
                new SelectListItem() { Value = "", Text = "-- Trạng thái ---" },
                new SelectListItem() { Value = OrderStatusEnum.New.ToString(), Text = OrderStatusEnum.New.GetDescription() },
                new SelectListItem() { Value = OrderStatusEnum.Accepted.ToString(), Text = OrderStatusEnum.Accepted.GetDescription() },
                new SelectListItem() { Value = OrderStatusEnum.Shipping.ToString(), Text = OrderStatusEnum.Shipping.GetDescription() },
                new SelectListItem() { Value = OrderStatusEnum.Completed.ToString(), Text = OrderStatusEnum.Completed.GetDescription() },
                new SelectListItem() { Value = OrderStatusEnum.Rejected.ToString(), Text = OrderStatusEnum.Rejected.GetDescription() },
                new SelectListItem() { Value = OrderStatusEnum.Cancelled.ToString(), Text = OrderStatusEnum.Cancelled.GetDescription() },
            };
        }

        ///shipper
        /// <summary>
        /// Danh sách người giao hàng (Shipper)
        /// </summary>
        /// <returns></returns>
        /// <summary>
        /// Danh sách người giao hàng (Shipper)
        /// </summary>
        /// <returns></returns>
        public static async Task<List<SelectListItem>> Shipper()
        {
            // 💡 1. Khởi tạo danh sách rỗng (Không tự add dòng "--Vui lòng chọn--" nữa vì file HTML đã làm rồi)
            var list = new List<SelectListItem>();

            // 💡 2. SỬA QUAN TRỌNG: Đổi PageSize = 0 thành int.MaxValue (lấy số lượng tối đa) để SQL không bị trả về 0 dòng
            var input = new PaginationSearchInput() { Page = 1, PageSize = int.MaxValue, SearchValue = "" };

            var result = await PartnerDataService.ListShippersAsync(input);

            // 💡 3. Kiểm tra xem CSDL có thực sự có dữ liệu không trước khi đưa vào list
            if (result != null && result.DataItems != null)
            {
                foreach (var item in result.DataItems)
                {
                    list.Add(new SelectListItem()
                    {
                        Value = item.ShipperID.ToString(),
                        Text = item.ShipperName
                    });
                }
            }

            return list;
        }
    }
}