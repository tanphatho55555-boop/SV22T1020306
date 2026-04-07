using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020306.BussinessLayers;
using SV22T1020306.Models.Common;
using SV22T1020306.Models.Partner;


namespace SV22T1020306.Admin.Controllers
{
    [Authorize]
    public class CustomerController : Controller
    {

        /// <summary>
        /// giao dien de nhap dau vao tim kiem va hien thi ket qua tim kiem
        /// </summary>
        /// <param name="searchValue"></param>
        /// <param name="page"></param>
        /// <returns></returns>
        private const string CUSTOMER_SEARCH_INPUT = "CustomerSearchInput";
        public IActionResult Index()
        {
            var input = ApplicationContext.GetSessionData<PaginationSearchInput>("CustomerSearchInput");
            if (input == null)
                input = new PaginationSearchInput()
                {
                    Page = 1,
                    PageSize = ApplicationContext.PageSize,
                    SearchValue = ""
                };
            return View();
        }
        /// <summary>
        /// tim kiem va tra vve ket qua duoi dang phan trang
        /// </summary>
        /// <returns></returns>
        public async Task<IActionResult> Search(PaginationSearchInput input)
        {
            var result = await PartnerDataService.ListCustomersAsync(input);
            ApplicationContext.SetSessionData("CUSTOMER_SEARCH_INPUT", input);
            return View(result);
        }
        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung Khách hàng";
            var model = new Customer()
            {
                CustomerID = 0
            };
            return View("Edit", model);
        }

        public async Task<IActionResult> Edit(int id)
        {
            ViewBag.Title = "Cập nhật Khách hàng";
            var model = await PartnerDataService.GetCustomerAsync(id);
            if (model == null) return RedirectToAction("Index");
            return View(model);
        }
        [HttpPost]
        public async Task<IActionResult> SaveData(Customer data)
        {
            try
            {
                ViewBag.Title = data.CustomerID == 0 ? "Bổ sung Khách hàng" : "Cập nhật Khách hàng";

                // ==========================================
                // 1. KIỂM TRA TÍNH HỢP LỆ (VALIDATION)
                // ==========================================
                if (string.IsNullOrWhiteSpace(data.CustomerName))
                    ModelState.AddModelError(nameof(data.CustomerName), "Vui lòng nhập tên của khách hàng");

                if (string.IsNullOrWhiteSpace(data.Email))
                    ModelState.AddModelError(nameof(data.Email), "Vui lòng nhập email của khách hàng");
                else if (!await PartnerDataService.ValidatelCustomerEmailAsync(data.Email, data.CustomerID))
                    ModelState.AddModelError(nameof(data.Email), "Email đã được sử dụng cho khách hàng khác");

                if (string.IsNullOrWhiteSpace(data.Province))
                    ModelState.AddModelError(nameof(data.Province), "Vui lòng chọn tỉnh thành");

                // Điều chỉnh các giá trị dữ liệu khác theo quy định (tránh bị null)
                if (string.IsNullOrEmpty(data.ContactName))
                    data.ContactName = "";
                if (string.IsNullOrEmpty(data.Phone))
                    data.Phone = "";
                if (string.IsNullOrEmpty(data.Address))
                    data.Address = "";

                // Nếu có bất kỳ lỗi nào ở trên, quay lại form và báo lỗi
                if (!ModelState.IsValid)
                {
                    return View("Edit", data);
                }

                // ==========================================
                // 2. LƯU DỮ LIỆU VÀO DATABASE
                // ==========================================
                if (data.CustomerID == 0)
                {
                    await PartnerDataService.AddCustomerAsync(data);
                }
                else
                {
                    await PartnerDataService.UpdateCustomerAsync(data);
                }

                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                // Ghi nhận lỗi hệ thống đột xuất (mất mạng, sập CSDL...)
                // Báo lỗi chung chung ra màn hình để người dùng biết
                ModelState.AddModelError(string.Empty, "Hệ thống đang bận hoặc có lỗi xảy ra. Vui lòng thử lại sau!");

                // Trả lại View Edit kèm theo dữ liệu người dùng đang gõ dở (để họ không phải gõ lại từ đầu)
                return View("Edit", data);
            }
        }
        public async Task<IActionResult> Delete(int id)
        {
            if (Request.Method == "POST")
            {
                await PartnerDataService.DeleteCustomerAsync(id);
                return RedirectToAction("Index");
            }
            var model = await PartnerDataService.GetCustomerAsync(id);
            if (model == null) return RedirectToAction("Index");

            ViewBag.AllowDelete = !(await PartnerDataService.IsUsedCustomerAsync(id));

            return View(model);
        }


        // =========================================================
        // 1. CHỨC NĂNG ĐỔI MẬT KHẨU
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> ChangePassword(int id)
        {
            var customer = await PartnerDataService.GetCustomerAsync(id);
            if (customer == null) return RedirectToAction("Index");

            ViewBag.Title = "Đổi mật khẩu nhân viên";
            return View(customer);
        }

        [HttpPost]
        public async Task<IActionResult> SavePassword(int customerID, string newPassword, string confirmPassword)
        {
            var customer = await PartnerDataService.GetCustomerAsync(customerID);
            if (customer == null) return RedirectToAction("Index");

            if (string.IsNullOrWhiteSpace(newPassword))
                ModelState.AddModelError("Error", "Vui lòng nhập mật khẩu mới!");
            else if (newPassword != confirmPassword)
                ModelState.AddModelError("Error", "Xác nhận mật khẩu không khớp!");

            if (!ModelState.IsValid)
                return View("ChangePassword", customer);
            string hashedPassword = CryptHelper.HashMD5(newPassword);
            bool result = await SecurityDataService.ChangePassword(UserTypes.Customer, customer.Email, hashedPassword);

            if (result) return RedirectToAction("Index");

            ModelState.AddModelError("Error", "Đổi mật khẩu thất bại. Vui lòng thử lại!");
            return View("ChangePassword", customer);
        }
    }
}