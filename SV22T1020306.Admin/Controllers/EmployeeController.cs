using SV22T1020306.BussinessLayers;
using Microsoft.AspNetCore.Mvc;
using SV22T1020306.Admin;
using SV22T1020306.Models.Common;
using SV22T1020306.Models.HR;

namespace SV22T1020306.Admin.Controllers
{
    public class EmployeeController : Controller
    {


        // Định nghĩa hằng số Tên Session (Dùng chung cho cả Get và Set để không bao giờ gõ nhầm)
        private const string EMPLOYEE_SEARCH_CONDITION = "EmployeeSearchCondition";

        /// <summary>
        /// Giao diện chính: Hiển thị form tìm kiếm và khung chứa kết quả
        /// </summary>
        public IActionResult Index()
        {
            // 1. Lấy điều kiện cũ từ Session ra
            var input = ApplicationContext.GetSessionData<PaginationSearchInput>(EMPLOYEE_SEARCH_CONDITION);

            // 2. Nếu chưa có (vào lần đầu) thì tạo mới
            if (input == null)
            {
                input = new PaginationSearchInput()
                {
                    Page = 1,
                    PageSize = ApplicationContext.PageSize,
                    SearchValue = ""
                };
            }

            // QUAN TRỌNG: Nhớ truyền input sang giao diện để nó nạp value vào ô tìm kiếm!
            return View(input);
        }

        /// <summary>
        /// Tìm kiếm và trả về kết quả dưới dạng phân trang
        /// </summary>
        public async Task<IActionResult> Search(PaginationSearchInput input)
        {
            // Ép cứng kích thước trang để tránh thao tác sửa HTML
            input.PageSize = ApplicationContext.PageSize;

            // 3. Cất điều kiện tìm kiếm mới nhất vào lại Session
            ApplicationContext.SetSessionData(EMPLOYEE_SEARCH_CONDITION, input);

            var result = await  HRDataService.ListEmployeesAsync(input);
            return View(result);
        }
        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung nhân viên";
            var model = new Employee()
            {
                EmployeeID = 0,
                IsWorking = true
            };
            return View("Edit", model);
        }

        public async Task<IActionResult> Edit(int id)
        {
            ViewBag.Title = "Cập nhật thông tin nhân viên";
            var model = await HRDataService.GetEmployeeAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> SaveData(Employee data, IFormFile? uploadPhoto)
        {
            try
            {
                ViewBag.Title = data.EmployeeID == 0 ? "Bổ sung nhân viên" : "Cập nhật thông tin nhân viên";

                //Kiểm tra dữ liệu đầu vào: FullName và Email là bắt buộc, Email chưa được sử dụng bởi nhân viên khác
                if (string.IsNullOrWhiteSpace(data.FullName))
                    ModelState.AddModelError(nameof(data.FullName), "Vui lòng nhập họ tên nhân viên");

                if (string.IsNullOrWhiteSpace(data.Email))
                    ModelState.AddModelError(nameof(data.Email), "Vui lòng nhập email nhân viên");
                else if (!await HRDataService.ValidateEmployeeEmailAsync(data.Email, data.EmployeeID))
                    ModelState.AddModelError(nameof(data.Email), "Email đã được sử dụng bởi nhân viên khác");

                if (!ModelState.IsValid)
                    return View("Edit", data);

                //Xử lý upload ảnh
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

                //Tiền xử lý dữ liệu trước khi lưu vào database
                if (string.IsNullOrEmpty(data.Address)) data.Address = "";
                if (string.IsNullOrEmpty(data.Phone)) data.Phone = "";
                if (string.IsNullOrEmpty(data.Photo)) data.Photo = "nophoto.png";

                //Lưu dữ liệu vào database (bổ sung hoặc cập nhật)
                if (data.EmployeeID == 0)
                {
                    await HRDataService.AddEmployeeAsync(data);
                }
                else
                {
                    await HRDataService.UpdateEmployeeAsync(data);
                }
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                //TODO: Ghi log lỗi căn cứ vào ex.Message và ex.StackTrace
                ModelState.AddModelError(string.Empty, "Hệ thống đang bận hoặc dữ liệu không hợp lệ. Vui lòng kiểm tra dữ liệu hoặc thử lại sau" + ex.Message);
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
        public IActionResult ChangePassword(int id)
        {
            return View();
        }
        public IActionResult ChangeRole(int id)
        {
            return View();
        }
    }
}