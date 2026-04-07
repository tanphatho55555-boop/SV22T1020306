using Microsoft.AspNetCore.Mvc;
using SV22T1020306.Admin;
using SV22T1020306.BusinessLayers;
using SV22T1020306.Models.Common;
using SV22T1020306.BussinessLayers;
using SV22T1020306.Models; // Quan trọng!
using SV22T1020306.Models.Common;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace SV22T1020306.Admin.Controllers
{
    public class CategoryController : Controller
    {
        /// <summary>
        /// tim kiem va hien thi danh sach loai hang
        /// </summary>
        /// <returns></returns>


        // Định nghĩa hằng số Tên Session (Dùng chung cho cả Get và Set để không bao giờ gõ nhầm)
        private const string CATEGORY_SEARCH_CONDITION = "CategorySearchCondition";

        /// <summary>
        /// Giao diện chính: Hiển thị form tìm kiếm và khung chứa kết quả
        /// </summary>
        public IActionResult Index()
        {
            // 1. Lấy điều kiện cũ từ Session ra
            var input = ApplicationContext.GetSessionData<PaginationSearchInput>(CATEGORY_SEARCH_CONDITION);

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
            ApplicationContext.SetSessionData(CATEGORY_SEARCH_CONDITION, input);

            var result = await CatalogDataService.ListCategoriesAsync(input);
            return View(result);
        }
        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung Loại hàng";
            var model = new SV22T1020306.Models.Catalog.Category()
            {
                CategoryID = 0
            };
            return View("Edit", model);
        }

        public async Task<IActionResult> Edit(int id)
        {
            ViewBag.Title = "Cập nhật Loại hàng";
            var model = await CatalogDataService.GetCategoryAsync(id);
            if (model == null) return RedirectToAction("Index");
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> SaveData(SV22T1020306.Models.Catalog.Category data)
        {
            try
            {
                ViewBag.Title = data.CategoryID == 0 ? "Bổ sung Loại hàng" : "Cập nhật Loại hàng";

                // 1. KIỂM TRA TÍNH HỢP LỆ (TODO)
                if (string.IsNullOrWhiteSpace(data.CategoryName))
                    ModelState.AddModelError(nameof(data.CategoryName), "Tên loại hàng không được để trống");

                if (!ModelState.IsValid)
                {
                    return View("Edit", data);
                }

                // 2. LƯU DỮ LIỆU
                if (data.CategoryID == 0)
                {
                    await CatalogDataService.AddCategoryAsync(data);
                }
                else
                {
                    await CatalogDataService.UpdateCategoryAsync(data);
                }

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
                await CatalogDataService.DeleteCategoryAsync(id);
                return RedirectToAction("Index");
            }

            var model = await CatalogDataService.GetCategoryAsync(id);
            if (model == null) return RedirectToAction("Index");

            // Kiểm tra xem loại hàng này có đang "chứa" mặt hàng nào không
            ViewBag.AllowDelete = !(await CatalogDataService.IsUsedCategoryAsync(id));
            return View(model);
        }

    }
}