using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020306.BusinessLayers;
using SV22T1020306.BussinessLayers;
using SV22T1020306.Models.Sales;
using System.Threading.Tasks;


namespace SV22T1020306.Shop.Controllers
{
    [Authorize]
    public class OrderController : Controller
    {
        /// <summary>
        /// XỬ LÝ ĐẶT HÀNG
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        public async Task<IActionResult> Checkout()
        {
            var cart = ShoppingCartHelper.GetShoppingCart();
            // Nếu giỏ trống hoặc bị lủng đáy, đuổi thẳng về trang chủ
            if (cart == null || cart.Count == 0)
            {
                return RedirectToAction("Index", "Home");
            }
            ViewBag.Provinces = await DictionaryDataService.ListProvincesAsync();
            return View(cart);
        }

        // 2. XỬ LÝ CHỐT ĐƠN VÀ LƯU VÀO DATABASE
        [HttpPost]
        public async Task<IActionResult> InitOrder(string deliveryProvince, string deliveryAddress)
        {
            var cart = ShoppingCartHelper.GetShoppingCart();
            if (cart == null || cart.Count == 0) return RedirectToAction("Index", "Home");

            // Kiểm tra xem khách có lười không điền địa chỉ không
            if (string.IsNullOrWhiteSpace(deliveryProvince) || string.IsNullOrWhiteSpace(deliveryAddress))
            {
                ModelState.AddModelError("Error", "Vui lòng nhập đầy đủ Tỉnh/Thành và Địa chỉ nhận hàng!");
                return View("Checkout", cart);
            }

            // Lấy thông tin khách hàng đang đăng nhập
            var userData = User.GetUserData();

            // Chuyển hàng từ "Giỏ" (CartItem) sang "Thùng" (OrderDetail) để đẩy vào DB
            List<OrderDetail> details = new List<OrderDetail>();
            foreach (var item in cart)
            {
                details.Add(new OrderDetail()
                {
                    ProductID = item.ProductID,
                    Quantity = item.Quantity,
                    SalePrice = item.SalePrice
                });
            }

            // GỌI DATABASE ĐỂ LƯU ĐƠN HÀNG
            // 🚨 Lưu ý: Hàm InitOrder của thầy thường cần (Mã NV, Mã KH, Tỉnh, Địa chỉ, Danh sách hàng).
            // Vì khách tự mua trên web nên không có Nhân viên lập đơn, mình truyền tạm Mã NV = 1 (hoặc số bất kỳ có trong bảng Employees).
            int employeeID = 1;
            int orderID = await SalesDataService.InitOrderAsync(employeeID, int.Parse(userData.UserId), deliveryProvince, deliveryAddress, details);

            if (orderID > 0)
            {
                ShoppingCartHelper.ClearCart();
                return RedirectToAction("Success", new { id = orderID });
            }

            ModelState.AddModelError("Error", "Lập đơn hàng thất bại do lỗi hệ thống (Có thể do Mã Nhân Viên không tồn tại)!");
            return View("Checkout", cart);
        }

        // TRANG THÔNG BÁO ĐẶT HÀNG THÀNH CÔNG
        public IActionResult Success(int id)
        {
            ViewBag.OrderID = id;
            return View();
        }

        // XEM CHI TIẾT ĐƠN HÀNG
        [HttpGet]
        public async Task<IActionResult> Details(int id = 0)
        {
            if (id <= 0) return RedirectToAction("Index");
            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null) return RedirectToAction("Index");

            var userData = User.GetUserData();
            if (order.CustomerID != int.Parse(userData.UserId))
            {
                return RedirectToAction("Index");
            }

            var details = await SalesDataService.ListDetailsAsync(id);
            ViewBag.Order = order;
            return View(details);
        }

        ///xem lịch sử đơn hàng và trạng thái đơn hàng
        [HttpGet]
        public async Task<IActionResult> Mine()
        {
            // 1. Lấy ID của khách hàng đang đăng nhập
            var userData = User.GetUserData();
            int customerId = int.Parse(userData.UserId);

            // 2. Gọi Service lấy danh sách đơn hàng
            // (Sửa lại tên Service cho đúng với project của bạn nhé)
            var orders = await SalesDataService.ListOrdersByCustomerAsync(customerId);

            return View(orders);
        }
    }
}
