using Microsoft.AspNetCore.Mvc;
using SV22T1020306.Admin;
using SV22T1020306.Models.Common;
using SV22T1020306.BussinessLayers;
using SV22T1020306.Models.Common;

namespace SV22T1020306.Admin.Controllers
{
    public class ShipperController : Controller
    {


        // Định nghĩa hằng số Tên Session (Dùng chung cho cả Get và Set để không bao giờ gõ nhầm)
        private const string SHIPPER_SEARCH_CONDITION = "ShipperSearchCondition";

        /// <summary>
        /// Giao diện chính: Hiển thị form tìm kiếm và khung chứa kết quả
        /// </summary>
        public IActionResult Index()
        {
            var input = ApplicationContext.GetSessionData<PaginationSearchInput>(SHIPPER_SEARCH_CONDITION);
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
        /// Tìm kiếm và trả về kết quả dưới dạng phân trang
        /// </summary>
        public async Task<IActionResult> Search(PaginationSearchInput input)
        {
            input.PageSize = ApplicationContext.PageSize;
            ApplicationContext.SetSessionData(SHIPPER_SEARCH_CONDITION, input);
            var result = await PartnerDataService.ListShippersAsync(input);
            return View(result);
        }

        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung Người giao hàng";
            var model = new SV22T1020306.Models.Partner.Shipper()
            {
                ShipperID = 0
            };
            return View("Edit", model);
        }

        public async Task<IActionResult> Edit(int id)
        {
            ViewBag.Title = "Cập nhật Người giao hàng";
            var model = await PartnerDataService.GetShipperAsync(id);
            if (model == null) return RedirectToAction("Index");
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> SaveData(SV22T1020306.Models.Partner.Shipper data)
        {
            try
            {
                ViewBag.Title = data.ShipperID == 0 ? "Bổ sung Người giao hàng" : "Cập nhật Người giao hàng";

                // 1. KIỂM TRA DỮ LIỆU (VALIDATION)
                if (string.IsNullOrWhiteSpace(data.ShipperName))
                    ModelState.AddModelError(nameof(data.ShipperName), "Tên người giao hàng không được để trống");

                if (string.IsNullOrWhiteSpace(data.Phone))
                    ModelState.AddModelError(nameof(data.Phone), "Vui lòng nhập số điện thoại");

                if (!ModelState.IsValid)
                {
                    return View("Edit", data);
                }

                // 2. LƯU DỮ LIỆU
                if (data.ShipperID == 0)
                {
                    await PartnerDataService.AddShipperAsync(data);
                }
                else
                {
                    await PartnerDataService.UpdateShipperAsync(data);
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
                await PartnerDataService.DeleteShipperAsync(id);
                return RedirectToAction("Index");
            }

            var model = await PartnerDataService.GetShipperAsync(id);
            if (model == null) return RedirectToAction("Index");

            // Kiểm tra xem Shipper này có đang đi giao đơn hàng nào không
            ViewBag.AllowDelete = !(await PartnerDataService.IsUsedShipperAsync(id));
            return View(model);
        }
    }
}