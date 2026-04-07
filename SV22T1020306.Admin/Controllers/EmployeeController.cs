using Microsoft.AspNetCore.Mvc;
using SV22T1020306.BussinessLayers;
using SV22T1020306.Models.Common;
using SV22T1020306.Models.HR;


namespace SV22T1020306.Admin.Controllers
{
    public class EmployeeController : Controller
    {
        private const string EMPLOYEE_SEARCH_CONDITION = "EmployeeSearchCondition";

        /// <summary>
        /// Giao diện chính: Hiển thị form tìm kiếm
        /// </summary>
        public IActionResult Index()
        {
            var input = ApplicationContext.GetSessionData<PaginationSearchInput>(EMPLOYEE_SEARCH_CONDITION);
            if (input == null)
            {
                input = new PaginationSearchInput()
                {
                    Page = 1,
                    PageSize = ApplicationContext.PageSize,
                    SearchValue = ""
                };
            }
            return View(input);
        }

        /// <summary>
        /// Tìm kiếm và trả về kết quả
        /// </summary>
        public async Task<IActionResult> Search(PaginationSearchInput input)
        {
            input.PageSize = ApplicationContext.PageSize;
            ApplicationContext.SetSessionData(EMPLOYEE_SEARCH_CONDITION, input);
            var result = await HRDataService.ListEmployeesAsync(input);
            return View(result);
        }

        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung nhân viên";
            var model = new Employee()
            {
                EmployeeID = 0,
                IsWorking = true,
                Photo = "nophoto.png"
            };
            return View("Edit", model);
        }

        public async Task<IActionResult> Edit(int id)
        {
            ViewBag.Title = "Cập nhật thông tin nhân viên";
            var model = await HRDataService.GetEmployeeAsync(id);
            if (model == null) return RedirectToAction("Index");
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> SaveData(Employee data, IFormFile? uploadPhoto)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(data.FullName))
                    ModelState.AddModelError(nameof(data.FullName), "Vui lòng nhập họ tên nhân viên");

                if (string.IsNullOrWhiteSpace(data.Email))
                    ModelState.AddModelError(nameof(data.Email), "Vui lòng nhập email nhân viên");
                else if (!await HRDataService.ValidateEmployeeEmailAsync(data.Email, data.EmployeeID))
                    ModelState.AddModelError(nameof(data.Email), "Email đã được sử dụng bởi nhân viên khác");

                if (!ModelState.IsValid)
                {
                    ViewBag.Title = data.EmployeeID == 0 ? "Bổ sung nhân viên" : "Cập nhật thông tin nhân viên";
                    return View("Edit", data);
                }
                if (uploadPhoto != null)
                {
                    var fileName = $"{Guid.NewGuid()}{Path.GetExtension(uploadPhoto.FileName)}";
                    var filePath = Path.Combine(ApplicationContext.WWWRootPath, "images/employees", fileName);
                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await uploadPhoto.CopyToAsync(stream);
                    }
                    data.Photo = fileName;
                }

                if (string.IsNullOrEmpty(data.Address)) data.Address = "";
                if (string.IsNullOrEmpty(data.Phone)) data.Phone = "";
                if (string.IsNullOrEmpty(data.Photo)) data.Photo = "nophoto.png";

                if (data.EmployeeID == 0)
                    await HRDataService.AddEmployeeAsync(data);
                else
                    await HRDataService.UpdateEmployeeAsync(data);

                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, "Lỗi hệ thống: " + ex.Message);
                return View("Edit", data);
            }
        }

        public async Task<IActionResult> Delete(int id)
        {
            if (Request.Method == "POST")
            {
                await HRDataService.DeleteEmployeeAsync(id);
                return RedirectToAction("Index");
            }

            var model = await HRDataService.GetEmployeeAsync(id);
            if (model == null) return RedirectToAction("Index");

            ViewBag.AllowDelete = !(await HRDataService.IsUsedEmployeeAsync(id));
            return View(model);
        }

        // =========================================================
        // 1. CHỨC NĂNG ĐỔI MẬT KHẨU
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> ChangePassword(int id)
        {
            var employee = await HRDataService.GetEmployeeAsync(id);
            if (employee == null) return RedirectToAction("Index");

            ViewBag.Title = "Đổi mật khẩu nhân viên";
            return View(employee);
        }

        [HttpPost]
        public async Task<IActionResult> SavePassword(int employeeID, string newPassword, string confirmPassword)
        {
            var employee = await HRDataService.GetEmployeeAsync(employeeID);
            if (employee == null) return RedirectToAction("Index");

            if (string.IsNullOrWhiteSpace(newPassword))
                ModelState.AddModelError("Error", "Vui lòng nhập mật khẩu mới!");
            else if (newPassword != confirmPassword)
                ModelState.AddModelError("Error", "Xác nhận mật khẩu không khớp!");

            if (!ModelState.IsValid)
                return View("ChangePassword", employee);
            // 💡 Mẹo: Nếu đồ án của bạn yêu cầu Hash mật khẩu bằng MD5 trước khi lưu
            string hashedPassword = CryptHelper.HashMD5(newPassword);
            bool result = await SecurityDataService.ChangePassword(UserTypes.Employee, employee.Email, hashedPassword);

            if (result) return RedirectToAction("Index");

            ModelState.AddModelError("Error", "Đổi mật khẩu thất bại. Vui lòng thử lại!");
            return View("ChangePassword", employee);
        }

        // =========================================================
        // 2. CHỨC NĂNG PHÂN QUYỀN
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> ChangeRole(int id)
        {
            var employee = await HRDataService.GetEmployeeAsync(id);
            if (employee == null) return RedirectToAction("Index");

            var allRoles = new Dictionary<string, string>
            {
                { "Quản lý khách hàng", "Thêm, sửa, xóa và xem danh sách khách hàng" },
                { "Quản lý mặt hàng", "Quản lý thông tin sản phẩm, giá bán, trạng thái" },
                { "Quản lý đơn hàng", "Tạo, xử lý và theo dõi đơn hàng" },
                { "Quản trị hệ thống", "Quản lý người dùng, phân quyền, cấu hình hệ thống" }
            };
            ViewBag.AllRoles = allRoles;

            // 💡 SỬA TẠI ĐÂY: Xóa bỏ 'await' và chỉ truyền 1 tham số duy nhất là Email
            ViewBag.GrantedRoles = SecurityDataService.GetUserRoles(employee.Email);

            return View(employee);
        }

        [HttpPost]
        public async Task<IActionResult> SaveRoles(int employeeID, List<string> roles)
        {
            var employee = await HRDataService.GetEmployeeAsync(employeeID);
            if (employee == null) return RedirectToAction("Index");

            if (roles == null) roles = new List<string>();

            // 💡 SỬA TẠI ĐÂY: Chỉ truyền 2 tham số (Email và List roles) 
            // Nếu hàm UpdateUserRoles của bạn cũng không phải async thì bỏ luôn await nhé
            SecurityDataService.UpdateUserRoles(employee.Email, roles);

            return RedirectToAction("Index");
        }
    }
}