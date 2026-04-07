using Microsoft.AspNetCore.Mvc;
using SV22T1020306.Admin;
using SV22T1020306.BusinessLayers;
using SV22T1020306.Models.Catalog;
using SV22T1020306.Models.Common;


namespace SV22T1020306.Admin.Controllers
{
    public class ProductController : Controller
    {
        // ======================= QUẢN LÝ THÔNG TIN CHUNG =======================
        private const int PAGE_SIZE = 10;

        // Định nghĩa hằng số Tên Session (Dùng chung cho cả Get và Set để không bao giờ gõ nhầm)
        private const string PRODUCT_SEARCH_CONDITION = "ProductSearchCondition";

        /// <summary>
        /// Giao diện chính: Hiển thị form tìm kiếm và khung chứa kết quả
        /// </summary>
        public async Task<IActionResult> Index()
        {
            // 1. Lấy điều kiện tìm kiếm từ Session (giữ nguyên logic cũ của bạn)
            var input = ApplicationContext.GetSessionData<ProductSearchInput>(PRODUCT_SEARCH_CONDITION);
            if (input == null)
            {
                input = new ProductSearchInput() { Page = 1, PageSize = PAGE_SIZE, SearchValue = "" };
            }
            var categories = await CatalogDataService.ListCategoriesAsync(new PaginationSearchInput { Page = 1, PageSize = int.MaxValue });
            ViewBag.Categories = categories.DataItems;
            var suppliers = await PartnerDataService.ListSuppliersAsync(new PaginationSearchInput { Page = 1, PageSize = int.MaxValue });
            ViewBag.Suppliers = suppliers.DataItems;

            return View(input);
        }

        /// <summary>
        /// Tìm kiếm và trả về kết quả dưới dạng phân trang
        /// </summary>
        public async Task<IActionResult> Search(ProductSearchInput input)
        {
            // Ép cứng kích thước trang để tránh thao tác sửa HTML
            input.PageSize = PAGE_SIZE;

            // 3. Cất điều kiện tìm kiếm mới nhất vào lại Session
            ApplicationContext.SetSessionData(PRODUCT_SEARCH_CONDITION, input);

            var result = await CatalogDataService.ListProductsAsync(input);
            return View(result);
        }
        // Bổ sung Mặt hàng
        public async Task<IActionResult> Create()
        {
            ViewBag.Title = "Bổ sung Mặt hàng";
            var model = new Product()
            {
                ProductID = 0,
                Photo = "noproduct.png"
            };

            // 🚨 SỬA LỖI SỐ 1: Bắt buộc phải bơm dữ liệu cho Create
            var categories = await CatalogDataService.ListCategoriesAsync(new PaginationSearchInput { Page = 1, PageSize = int.MaxValue });
            ViewBag.Categories = categories.DataItems;

            var suppliers = await PartnerDataService.ListSuppliersAsync(new PaginationSearchInput { Page = 1, PageSize = int.MaxValue });
            ViewBag.Suppliers = suppliers.DataItems;

            return View("Edit", model);
        }

        // Cập nhật Mặt hàng
        public async Task<IActionResult> Edit(int id)
        {
            var model = await CatalogDataService.GetProductAsync(id);
            if (model == null) return RedirectToAction("Index");
            ViewBag.ProductID = id;

            // PHẢI CÓ 2 DÒNG NÀY:
            var categories = await CatalogDataService.ListCategoriesAsync(new PaginationSearchInput { Page = 1, PageSize = int.MaxValue });
            ViewBag.Categories = categories.DataItems;

            var suppliers = await PartnerDataService.ListSuppliersAsync(new PaginationSearchInput { Page = 1, PageSize = int.MaxValue });
            ViewBag.Suppliers = suppliers.DataItems;

            ViewBag.Photos = await CatalogDataService.ListPhotoAsync(id);
            ViewBag.Attributes = await CatalogDataService.ListAttributesAsync(id);

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> SaveData(Product data, IFormFile? uploadPhoto)
        {
            // 1. Gom tất cả lỗi kiểm tra thủ công lên trên cùng
            if (string.IsNullOrWhiteSpace(data.ProductName))
                ModelState.AddModelError(nameof(data.ProductName), "Tên mặt hàng không được để trống");
            if (data.CategoryID <= 0)
                ModelState.AddModelError(nameof(data.CategoryID), "Vui lòng chọn loại hàng");
            if (data.SupplierID <= 0)
                ModelState.AddModelError(nameof(data.SupplierID), "Vui lòng chọn nhà cung cấp");
            if (data.Price < 0)
                ModelState.AddModelError(nameof(data.Price), "Giá bán không được nhỏ hơn 0");

            // 2. 🚨 SỬA LỖI SỐ 2: Nếu có BẤT KỲ lỗi nào, nạp lại ViewBag 1 lần duy nhất rồi trả về View
            if (!ModelState.IsValid)
            {
                var categories = await CatalogDataService.ListCategoriesAsync(new PaginationSearchInput { Page = 1, PageSize = int.MaxValue });
                ViewBag.Categories = categories.DataItems;

                var suppliers = await PartnerDataService.ListSuppliersAsync(new PaginationSearchInput { Page = 1, PageSize = int.MaxValue });
                ViewBag.Suppliers = suppliers.DataItems;

                return View("Edit", data);
            }

            // 3. Nếu dữ liệu sạch đẹp không có lỗi, tiến hành lưu
            try
            {
                if (uploadPhoto != null)
                {
                    string fileName = $"{DateTime.Now.Ticks}_{uploadPhoto.FileName}";
                    // Bạn nhớ using System.IO; trên đầu file nếu nó báo lỗi Path nhé
                    string filePath = Path.Combine(ApplicationContext.WWWRootPath, "images/products", fileName);

                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await uploadPhoto.CopyToAsync(stream);
                    }
                    data.Photo = fileName;
                }

                if (data.ProductID == 0)
                    await CatalogDataService.AddProductAsync(data);
                else
                    await CatalogDataService.UpdateProductAsync(data);

                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, "Lỗi: " + ex.Message);

                // 🚨 NẾU VÀO CATCH CŨNG PHẢI NẠP LẠI VIEWBAG!
                var categories = await CatalogDataService.ListCategoriesAsync(new PaginationSearchInput { Page = 1, PageSize = int.MaxValue });
                ViewBag.Categories = categories.DataItems;

                var suppliers = await PartnerDataService.ListSuppliersAsync(new PaginationSearchInput { Page = 1, PageSize = int.MaxValue });
                ViewBag.Suppliers = suppliers.DataItems;

                return View("Edit", data);
            }
        }

        public async Task<IActionResult> Delete(int id)
        {
            if (Request.Method == "POST")
            {
                await CatalogDataService.DeleteProductAsync(id);
                return RedirectToAction("Index");
            }
            var model = await CatalogDataService.GetProductAsync(id);
            if (model == null) return RedirectToAction("Index");

            ViewBag.AllowDelete = !(await CatalogDataService.IsUsedProductAsync(id));
            return View(model);
        }

        // Xem chi tiết (Read-only)
        public async Task<IActionResult> Detail(int id)
        {
            ViewBag.Title = "Thông tin chi tiết Mặt hàng";
            var model = await CatalogDataService.GetProductAsync(id);
            if (model == null) return RedirectToAction("Index");

            // Lấy thêm danh sách ảnh và thuộc tính để hiển thị cho đủ bộ
            ViewBag.Attributes = await CatalogDataService.ListAttributesAsync(id);
            ViewBag.Photos = await CatalogDataService.ListPhotoAsync(id);

            return View(model);
        }

        // ======================= QUẢN LÝ THUỘC TÍNH (Attribute) =======================
        // Hiển thị danh sách thuộc tính của mặt hàng
        public IActionResult ListAttribute(int id)
        {
            ViewBag.Title = "Quản lý Thuộc tính";
            return View();
        }

        // Bổ sung thuộc tính (Gọi giao diện nhập liệu)
        // Bổ sung thuộc tính (GET)
        public IActionResult AddAttribute(int id)
        {
            ViewBag.Title = "Bổ sung Thuộc tính";
            var model = new ProductAttribute()
            {
                ProductID = id,
                AttributeID = 0,
                DisplayOrder = 1 // Thứ tự hiển thị mặc định
            };
            return View("EditAttribute", model);
        }

        // Sửa thuộc tính (GET)
        public async Task<IActionResult> EditAttribute(int id, long attributeId)
        {
            ViewBag.Title = "Cập nhật Thuộc tính";
            var model = await CatalogDataService.GetAttributeAsync(attributeId);
            if (model == null) return RedirectToAction("Edit", new { id });
            return View(model);
        }

        // Lưu thuộc tính (POST)
        [HttpPost]
        public async Task<IActionResult> SaveAttribute(ProductAttribute data)
        {
            if (string.IsNullOrWhiteSpace(data.AttributeName))
                ModelState.AddModelError(nameof(data.AttributeName), "Tên thuộc tính không được để trống");
            if (string.IsNullOrWhiteSpace(data.AttributeValue))
                ModelState.AddModelError(nameof(data.AttributeValue), "Giá trị thuộc tính không được để trống");

            if (!ModelState.IsValid) return View("EditAttribute", data);

            if (data.AttributeID == 0)
                await CatalogDataService.AddAttributeAsync(data);
            else
                await CatalogDataService.UpdateAttributeAsync(data);

            // Lưu xong thì quay về trang chỉnh sửa mặt hàng tổng
            return RedirectToAction("Edit", new { id = data.ProductID });
        }

        // Xóa thuộc tính
        public async Task<IActionResult> DeleteAttribute(int id, long attributeId)
        {
            await CatalogDataService.DeleteAttributeAsync(attributeId);
            return RedirectToAction("Edit", new { id });
        }

        public IActionResult ListPhotos(int id)
        {
            ViewBag.Title = "Quản lý Thư viện ảnh";
            return View();
        }
        // Bổ sung ảnh (GET)
        public IActionResult CreatePhoto(int id)
        {
            ViewBag.Title = "Bổ sung ảnh";
            var model = new ProductPhoto()
            {
                ProductID = id, // Phải gán ID mặt hàng vào đây!
                PhotoID = 0,
                DisplayOrder = 1
            };
            return View("EditPhoto", model);
        }

        // Sửa ảnh (GET)
        public async Task<IActionResult> EditPhoto(int id, long photoId)
        {
            ViewBag.Title = "Cập nhật ảnh";
            var model = await CatalogDataService.GetPhotoAsync(photoId);
            if (model == null) return RedirectToAction("Edit", new { id });
            return View(model);
        }

        // Lưu ảnh phụ (POST)
        [HttpPost]
        [HttpPost]
        public async Task<IActionResult> SavePhoto(ProductPhoto data, IFormFile? uploadPhoto)
        {
            // 1. "TẤM KHIÊN" CHỐNG NULL CHO SQL SERVER
            if (string.IsNullOrWhiteSpace(data.Description))
            {
                data.Description = ""; // Tự động gán chuỗi rỗng nếu người dùng không nhập
            }

            if (string.IsNullOrWhiteSpace(data.Photo))
            {
                data.Photo = "noproduct.png";
            }

            // 2. Xử lý upload file
            if (uploadPhoto != null)
            {
                string fileName = $"{DateTime.Now.Ticks}_{uploadPhoto.FileName}";
                string filePath = Path.Combine(ApplicationContext.WWWRootPath, "images/products", fileName);
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await uploadPhoto.CopyToAsync(stream);
                }
                data.Photo = fileName;
            }

            // 3. Lưu vào Database
            if (data.PhotoID == 0)
                await CatalogDataService.AddPhotoAsync(data);
            else
                await CatalogDataService.UpdatePhotoAsync(data);

            return RedirectToAction("Edit", new { id = data.ProductID });
        }

        // Xóa ảnh phụ
        public async Task<IActionResult> DeletePhoto(int id, long photoId)
        {
            await CatalogDataService.DeletePhotoAsync(photoId);
            return RedirectToAction("Edit", new { id });
        }

        // Các hàm Upload, Delete ảnh sẽ xử lý sau
    }
}