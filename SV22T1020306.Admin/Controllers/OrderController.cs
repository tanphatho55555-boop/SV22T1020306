using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020306.Admin;
using SV22T1020306.BusinessLayers;
using SV22T1020306.BussinessLayers;
using SV22T1020306.Models.Catalog;
using SV22T1020306.Models.Common;
using SV22T1020306.Models.Sales;


namespace SV22T1020306.Admin.Controllers
{
    /// <summary>
    /// cac chuc nang lien quan den nghiep vu ban hang
    /// </summary>
    /// <returns></returns>
    [Authorize(Roles = $"{WebUserRoles.Sale}, {WebUserRoles.Administrator}")]
    public class OrderController : Controller
    {
        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>

        private const string ORDER_SEARCH_CONDITION = "OrderSearchCondition";

        public IActionResult Index()
        {
            var input = ApplicationContext.GetSessionData<OrderSearchInput>(ORDER_SEARCH_CONDITION);
            if (input == null)
            {
                input = new OrderSearchInput()
                {
                    Page = 1,
                    PageSize = ApplicationContext.PageSize,
                    SearchValue = "",
                    Status = 0, // 0: Tất cả trạng thái (Hoặc gán giá trị mặc định của Enum)
                    DateFrom = null,
                    DateTo = null
                };
            }
            return View(input);
        }
        public async Task<IActionResult> Search(OrderSearchInput input)
        {
            if (input.Page <= 0) input.Page = 1;
            if (input.PageSize <= 0) input.PageSize = 20;
            //input.PageSize = ApplicationContext.PageSize;

            // 1. CHỐNG BẪY NULL TÊN KHÁCH HÀNG (Cực kỳ quan trọng)
            input.SearchValue = input.SearchValue ?? "";

            // 2. CHỐNG BẪY NGÀY THÁNG RỖNG (Mặc định tìm từ năm 2000 đến năm 2030)
            if (input.DateFrom == null || input.DateFrom.Value.Year < 2000)
            {
                input.DateFrom = new DateTime(2000, 1, 1);
            }
            if (input.DateTo == null || input.DateTo.Value.Year < 2000)
            {
                input.DateTo = new DateTime(2030, 12, 31);
            }

            // 3. KÉO DÀI NGÀY KẾT THÚC ĐẾN TẬN 23:59:59 (Để không sót đơn hàng trong ngày)
            if (input.DateTo.HasValue)
            {
                input.DateTo = input.DateTo.Value.Date.AddHours(23).AddMinutes(59).AddSeconds(59);
            }

            // Lưu lại điều kiện tìm kiếm
            ApplicationContext.SetSessionData(ORDER_SEARCH_CONDITION, input);

            // Xuống Database lấy hàng
            var result = await SV22T1020306.BussinessLayers.SalesDataService.ListOrdersAsync(input);

            return PartialView(result);
        }

        // 2. Giao diện Lập đơn hàng mới
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var input = ApplicationContext.GetSessionData<ProductSearchInput>(SEARCH_PRODUCT);
            if (input == null)
            {
                input = new ProductSearchInput()
                {
                    Page = 1,
                    PageSize = ApplicationContext.PageSize,
                    SearchValue = ""
                };
            }

            // 1. Lấy danh sách Khách hàng bỏ vào ViewBag (Trang 1, lấy tối đa)
            var customerResult = await PartnerDataService.ListCustomersAsync(new PaginationSearchInput { Page = 1, PageSize = int.MaxValue });
            ViewBag.Customers = customerResult.DataItems;

            // 2. Lấy danh sách Tỉnh/Thành phố bỏ vào ViewBag
            // (LƯU Ý: Nếu thầy giáo đặt tên hàm khác, bạn gõ DictionaryDataService. rồi chọn tên hàm cho đúng nhé)
            ViewBag.Provinces = await DictionaryDataService.ListProvincesAsync();

            return View(input);
        }
        private const string SEARCH_PRODUCT = "SearchProductToSale";
        public async Task<IActionResult> SearchProduct(ProductSearchInput input)
        {
            var result = await CatalogDataService.ListProductsAsync(input);
            ApplicationContext.SetSessionData(SEARCH_PRODUCT, input);
            return View(result);
        }

        ///xem gio hang
        public IActionResult ShowCart()
        {
            var cart = ShoppingCartHelper.GetShoppingCart();
            return View(cart);
        }
        /// <summary>
        /// hien thi thong tin cua 1 don hang va dieu huong den cac chuc nang
        /// xu ly don hang
        /// </summary>
        /// <param name="id">ma cua don hang</param>
        /// <returns></returns>
        #region xem va xu ly don hang
        public async Task<IActionResult> Detail(int id)
        {
            ViewBag.Title = "Chi tiết đơn hàng";

            // 1. Lấy thông tin đơn hàng
            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null) return RedirectToAction("Index");

            // 2. Lấy danh sách mặt hàng trong đơn
            var details = await SalesDataService.ListDetailsAsync(id);
            ViewBag.OrderDetails = details;

            return View(order);
        }
        /// <summary>
        /// them hang vao gio hang hoac don hang
        /// </summary>
        /// <param name="id"></param>
        /// <param name="productId"></param>
        /// <returns></returns>
        [HttpPost]
        public IActionResult AddCartItem(int productId = 0, int quantity = 0, decimal price = 0)
        {
            //TODO: kIEM tra du lieu
            var product = CatalogDataService.GetProductAsync(productId).Result;
            if (product == null)
                return Json(new ApiResult(0, "Sản phẩm không tồn tại!"));
            if (!product.IsSelling)
                return Json(new ApiResult(0, "Sản phẩm này đã ngừng kinh doanh!"));
            // them hang vao gio hang
            var item = new OrderDetailViewInfo()
            {
                ProductID = productId,
                ProductName = product.ProductName,
                Unit = product.Unit,
                Photo = product.Photo ?? "nophoto.png",
                Quantity = quantity,
                SalePrice = price
            };
            ShoppingCartHelper.AddItemToCart(item);
            return Json(new ApiResult(1, ""));
        }
        /// <summary>
        /// cap nhat thong tin cua 1 mat hang trong gio hang hoac trong don hang da ton tai
        /// </summary>
        /// <param name="id"></param>
        /// <param name="productId"></param>
        /// <returns></returns>
        [HttpGet]
        public IActionResult EditCartItem(int productId = 0)
        {
            // Lấy giỏ hàng hiện tại
            var cart = ShoppingCartHelper.GetShoppingCart();
            // Tìm mặt hàng cần sửa
            var item = cart.FirstOrDefault(m => m.ProductID == productId);
            if (item == null)
            {
                TempData["ErrorMessage"] = "Mặt hàng không tồn tại trong giỏ!";
                return RedirectToAction("Create");
            }
            return PartialView(item);
        }

        // === THÊM HÀM NÀY ĐỂ XỬ LÝ LÚC BẤM CẬP NHẬT (POST) ===
        [HttpPost]
        public IActionResult UpdateCartItem(int productId = 0, int quantity = 0, decimal salePrice = 0)
        {
            var item = new OrderDetailViewInfo()
            {
                ProductID = productId,
                Quantity = quantity,
                SalePrice = salePrice
            };
            ShoppingCartHelper.UpdateItemInCart(productId, quantity, salePrice); // Hàm này có sẵn trong Helper của bạn
            return Json(new ApiResult(1, ""));
        }

        [HttpGet]
        public IActionResult DeleteCartItem(int productId = 0)
        {
            ViewBag.ProductID = productId; // Ném mã hàng sang cho View xác nhận
            return PartialView();
        }

        [HttpPost]
        public IActionResult DeleteCartItem(int productId = 0, string act = "")
        {
            // Biến đổi hàm POST của bạn một tí để phân biệt với hàm GET
            ShoppingCartHelper.RemoveItemFromCart(productId);
            return Json(new ApiResult(1, ""));
        }
        [HttpGet]
        public IActionResult ClearCart()
        {
            return PartialView();
        }

        [HttpPost]
        public IActionResult ClearCart(string act = "")
        {
            ShoppingCartHelper.ClearCart(); // Hàm này để xóa sạch giỏ hàng
            return Json(new ApiResult(1, ""));
        }
        #endregion
        [HttpPost]
        public async Task<IActionResult> Init(int customerID = 0, string deliveryProvince = "", string deliveryAddress = "")
        {
            // 1. Kiểm tra giỏ hàng có đồ không?
            var cart = ShoppingCartHelper.GetShoppingCart();
            if (cart == null || cart.Count == 0)
            {
                TempData["ErrorMessage"] = "Giỏ hàng đang trống. Vui lòng chọn mặt hàng trước khi lập đơn!";
                return RedirectToAction("Create");
            }

            // 2. Kiểm tra người dùng đã chọn đủ thông tin chưa?
            if (customerID <= 0 || string.IsNullOrWhiteSpace(deliveryProvince) || string.IsNullOrWhiteSpace(deliveryAddress))
            {
                TempData["ErrorMessage"] = "Vui lòng chọn Khách hàng, Tỉnh/Thành và nhập Địa chỉ giao hàng!";
                return RedirectToAction("Create");
            }

            // 3. Chuẩn bị dữ liệu để lưu
            // Tạm thời gán mã nhân viên lập đơn = 1 (Sau này bạn có thể lấy từ Session User đăng nhập)
            int employeeID = 1;

            // Chuyển danh sách trong Giỏ hàng thành danh sách Chi tiết đơn hàng (OrderDetail)
            // Tùy thuộc vào cấu trúc Models của thầy giáo mà tên biến có thể hơi khác, bạn linh hoạt nhé.
            var orderDetails = cart.Select(item => new OrderDetail()
            {
                ProductID = item.ProductID,
                Quantity = item.Quantity,
                SalePrice = item.SalePrice
            }).ToList();

            // 4. Gọi Service để cất vào Database
            // (Nếu hàm của thầy giáo không có đuôi Async thì bạn bỏ chữ await và Async đi nhé)
            int orderID = await SalesDataService.InitOrderAsync(employeeID, customerID, deliveryProvince, deliveryAddress, orderDetails);

            // 5. Kiểm tra kết quả trả về
            if (orderID > 0)
            {
                // Lưu thành công -> Xóa sạch giỏ hàng hiện tại đi
                ShoppingCartHelper.ClearCart();
                TempData["SuccessMessage"] = "Khởi tạo đơn hàng thành công!";

                // Chuyển thẳng người dùng sang trang Xem chi tiết cái đơn vừa lập
                return RedirectToAction("Detail", new { id = orderID });
            }
            else
            {
                TempData["ErrorMessage"] = "Rất tiếc! Không thể lập đơn hàng lúc này do lỗi hệ thống.";
                return RedirectToAction("Create");
            }
        }
        /// <summary>
        /// duyet chap nhan don hang
        /// </summary>
        /// <param name="orderId"></param>
        /// <returns></returns>
        /// <summary>
        /// Duyệt chấp nhận đơn hàng
        /// </summary>
        /// <param name="id">Mã đơn hàng cần duyệt</param>
        /// <returns></returns>
        public async Task<IActionResult> Accept(int id)
        {
            if (Request.Method == "POST")
            {
                var userData = User.GetUserData();
                if (userData == null || !int.TryParse(userData.UserId, out var employeeId))
                    return Json(new ApiResult(0, "Không xác định được nhân viên đăng nhập"));

                var ok = await SalesDataService.AcceptOrderAsync(id, employeeId);
                if (!ok)
                    return Json(new ApiResult(0, "Duyệt đơn hàng không thành công"));

                return Json(new ApiResult(1, ""));

            }
            ViewBag.OrderId = id;
            return PartialView();
        }
        /// <summary>
        /// Chuyển hàng cho người giao hàng
        /// </summary>
        /// <param name="id">Mã đơn hàng cần chuyền</param>
        /// <returns></returns>

        [HttpGet]
        public IActionResult Shipping(int id)
        {
            ViewBag.OrderId = id;
            return PartialView();
        }

        [HttpPost]
        public async Task<IActionResult> Shipping(int id, int shipperId)
        {
            var ok = await SalesDataService.ShipOrderAsync(id, shipperId);
            if (!ok)
                return Json(new ApiResult(0, "Chuyển giao hàng không thành công"));

            return Json(new ApiResult(1, ""));
        }
        /// <summary>
        /// Kết thúc thành công công đơn hàng
        /// </summary>
        /// <param name="id">Mã đơn hàng</param>
        /// <returns></returns>
        public async Task<IActionResult> Finish(int id)
        {
            if (Request.Method == "POST")
            {

                var ok = await SalesDataService.CompleteOrderAsync(id);
                if (!ok)
                    return Json(new ApiResult(0, "Hoàn thành đơn hàng không thành công"));

                return Json(new ApiResult(1, ""));

            }
            ViewBag.OrderId = id;
            return PartialView();

        }
        /// <summary>
        /// Từ chối đơn hàng
        /// </summary>
        /// <param name="id">Mã đơn hàng</param>
        /// <returns></returns>
        public async Task<IActionResult> Reject(int id)
        {
            if (Request.Method == "POST")
            {
                var userData = User.GetUserData();
                if (userData == null || !int.TryParse(userData.UserId, out var employeeId))
                    return Json(new ApiResult(0, "Không xác định được nhân viên đăng nhập"));

                var ok = await SalesDataService.RejectOrderAsync(id, employeeId);
                if (!ok)
                    return Json(new ApiResult(0, "Từ chối đơn hàng không thành công"));

                return Json(new ApiResult(1, ""));
            }
            ViewBag.OrderId = id;
            return PartialView();
        }
        /// <summary>
        /// Hủy đơn hàng
        /// </summary>
        /// <param name="id">Mã đơn hàng</param>
        /// <returns></returns>
        public async Task<IActionResult> Cancel(int id)
        {
            if (Request.Method == "POST")
            {
                var userData = User.GetUserData();
                if (userData == null || !int.TryParse(userData.UserId, out var employeeId))
                    return Json(new ApiResult(0, "Không xác định được nhân viên đăng nhập"));

                var ok = await SalesDataService.CancelOrderAsync(id, employeeId);
                if (!ok)
                    return Json(new ApiResult(0, "Hủy đơn hàng không thành công"));

                return Json(new ApiResult(1, ""));
            }
            ViewBag.OrderId = id;
            return PartialView();
        }

        /// <summary>
        /// Xóa đơn hàng
        /// </summary>
        public async Task<IActionResult> Delete(int id)
        {
            var isSuccess = await SalesDataService.DeleteOrderAsync(id);
            if (!isSuccess)
            {
                TempData["ErrorMessage"] = "Không thể xóa đơn hàng này (Có thể đơn hàng không ở trạng thái Hủy/Từ chối)!";
                return RedirectToAction("Detail", new { id = id });
            }
            // Xóa thành công thì bay về danh sách
            return RedirectToAction("Index");
        }
    }
}