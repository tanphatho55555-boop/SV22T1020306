using Microsoft.AspNetCore.Mvc;
using SV22T1020306.BusinessLayers;
using SV22T1020306.Models.Catalog;
using SV22T1020306.Models.Common;
using SV22T1020306.Shop.Models;
using System.Diagnostics;

namespace SV22T1020306.Shop.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;

        public HomeController(ILogger<HomeController> logger)
        {
            _logger = logger;
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
        // 1. Thêm 3 tham số (categoryId, minPrice, maxPrice) vào để "hứng" dữ liệu từ Form gửi lên
        public async Task<IActionResult> Index(int page = 1, string searchValue = "", int categoryId = 0, decimal minPrice = 0, decimal maxPrice = 0)
        {
            // 2. Gói TẤT CẢ các tiêu chí lọc vào cái "hộp" Input để gửi xuống tầng Service
            var input = new ProductSearchInput()
            {
                Page = page,
                PageSize = 12,
                SearchValue = searchValue ?? "",
                CategoryID = categoryId, // Lọc theo danh mục
                MinPrice = minPrice,     // Lọc theo giá thấp nhất
                MaxPrice = maxPrice      // Lọc theo giá cao nhất
            };

            // Gọi lấy danh sách sản phẩm 
            var model = await CatalogDataService.ListProductsAsync(input);

            // 3. Lấy danh sách danh mục để đổ vào Dropdown 
            var catInput = new PaginationSearchInput()
            {
                Page = 1,
                PageSize = 100,
                SearchValue = ""
            };
            var categoryResult = await CatalogDataService.ListCategoriesAsync(catInput);
            ViewBag.Categories = categoryResult.DataItems;

           
            ViewBag.SearchValue = searchValue;
            ViewBag.CategoryID = categoryId;
            ViewBag.MinPrice = minPrice;
            ViewBag.MaxPrice = maxPrice;

            return View(model);
        }

        /// <summary>
        /// Chi tiet 
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        [HttpGet]
        public async Task<IActionResult> Details(int id = 0)
        {
            var product = await CatalogDataService.GetProductAsync(id);
            if (product == null)
            {
                return RedirectToAction("Index");
            }
            return View(product);
        }
    }
}