using Microsoft.AspNetCore.Mvc;
using SV22T1020306.Admin;
using SV22T1020306.Models.Common;
using SV22T1020306.Models.Partner;
using SV22T1020306.BusinessLayers;
using SV22T1020306.Models;
using SV22T1020306.Models.Common;
using SV22T1020306.Models.Partner;

namespace SV22T1020306.Admin.Controllers
{
    public class SupplierController : Controller
    {


        // Định nghĩa hằng số Tên Session (Dùng chung cho cả Get và Set để không bao giờ gõ nhầm)
        private const string SUPPLIER_SEARCH_CONDITION = "SupplierSearchCondition";

        /// <summary>
        /// Giao diện chính: Hiển thị form tìm kiếm và khung chứa kết quả
        /// </summary>
        public IActionResult Index()
        {
            // 1. Lấy điều kiện cũ từ Session ra
            var input = ApplicationContext.GetSessionData<PaginationSearchInput>(SUPPLIER_SEARCH_CONDITION);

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
            ApplicationContext.SetSessionData(SUPPLIER_SEARCH_CONDITION, input);

            var result = await PartnerDataService.ListSuppliersAsync(input);
            return View(result);
        }
        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung Nhà cung cấp";
            var model = new Supplier()
            {
                SupplierID = 0
            };
            return View("Edit", model);
        }

        public async Task<IActionResult> Edit(int id)
        {
            ViewBag.Title = "Cập nhật nha cung cap";
            var model = await PartnerDataService.GetSupplierAsync(id);
            if (model == null) return RedirectToAction("Index");
            return View(model);
        }
        [HttpPost]
        public async Task<IActionResult> SaveData(Supplier data)
        {
            try
            {
                ViewBag.Title = data.SupplierID == 0 ? "Bổ sung Nha cung cap" : "Cập nhật nha cung cap";

                // ==========================================
                // 1. KIỂM TRA TÍNH HỢP LỆ (VALIDATION)
                // ==========================================
                if (string.IsNullOrWhiteSpace(data.SupplierName))
                    ModelState.AddModelError(nameof(data.SupplierName), "Vui lòng nhập tên của nha cung cap");

                if (string.IsNullOrWhiteSpace(data.Email))
                    ModelState.AddModelError(nameof(data.Email), "Vui lòng nhập email của nha cung cap");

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
                if (data.SupplierID == 0)
                {
                    await PartnerDataService.AddSupplierAsync(data);
                }
                else
                {
                    await PartnerDataService.UpdateSupplierAsync(data);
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
                await PartnerDataService.DeleteSupplierAsync(id);
                return RedirectToAction("Index");
            }
            var model = await PartnerDataService.GetSupplierAsync(id);
            if (model == null) return RedirectToAction("Index");

            ViewBag.AllowDelete = !(await PartnerDataService.IsUsedSupplierAsync(id));

            return View(model);
        }
    }
}