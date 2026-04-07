using Microsoft.AspNetCore.Mvc;
using SV22T1020306.BusinessLayers;
using SV22T1020306.Models.Sales;


namespace SV22T1020306.Shop.Controllers
{
    public class CartController : Controller
    {
        // 1. xem Giỏ hàng
        public IActionResult Index()
        {
            var cart = ShoppingCartHelper.GetShoppingCart();
            return View(cart);
        }

        // 2. Xử lý Thêm hàng vào giỏ
        [HttpPost]
        public async Task<IActionResult> Add(int productId, int quantity = 1)
        {
            // 🔍 X-Quang 1: Kiểm tra xem có nhận được ID từ giao diện HTML không?
            if (productId == 0)
                return Content("LỖI BƯỚC 1: Code không nhận được mã sản phẩm! Hãy kiểm tra lại thẻ <input type='hidden' name='productId'> ngoài file HTML.");

            // 🔍 X-Quang 2: Kiểm tra xem DB có sản phẩm này không?
            var product = await CatalogDataService.GetProductAsync(productId);
            if (product == null)
                return Content($"LỖI BƯỚC 2: Không tìm thấy sản phẩm số {productId} trong Database!");

            // 3. Tiến hành thêm vào giỏ
            var item = new OrderDetailViewInfo // (Nhớ sửa tên CartItem thành tên Class giỏ hàng của bạn nhé)
            {
                ProductID = product.ProductID,
                ProductName = product.ProductName,
                Photo = product.Photo ?? "nophoto.png",
                Quantity = quantity,
                SalePrice = product.Price
            };
            ShoppingCartHelper.AddItemToCart(item);

            // 🔍 X-Quang 3: Kiểm tra xem Session có thực sự nhớ không?
            var cart = ShoppingCartHelper.GetShoppingCart();
            if (cart == null || cart.Count == 0)
            {
                return Content("LỖI BƯỚC 3: Thêm vào giỏ thành công nhưng Session lại bị xóa sạch! Vấn đề nằm bên trong file ShoppingCartHelper.cs của bạn (Khả năng cao là thêm xong nhưng quên lệnh lưu đè lại vào Session).");
            }

            // Nếu vượt qua cả 3 vòng kiểm tra -> Trở về giỏ hàng ngon lành!
            return RedirectToAction("Index");
        }
        // 3. Xóa 1 món khỏi giỏ
        public IActionResult Remove(int id)
        {
            ShoppingCartHelper.RemoveItemFromCart(id);
            return RedirectToAction("Index");
        }

        // 4. Xóa sạch giỏ hàng
        public IActionResult Clear()
        {
            ShoppingCartHelper.ClearCart();
            return RedirectToAction("Index");
        }

        ///update
        [HttpPost]
        public IActionResult Update(int productId, int quantity)
        {
            // 1. Nếu khách bấm nút trừ (-) về 0 hoặc số âm, ta xóa luôn món đó khỏi giỏ
            if (quantity <= 0)
            {
                ShoppingCartHelper.RemoveItemFromCart(productId);
            }
            else
            {
                // 2. Nếu số lượng > 0, ta lấy giá cũ và cập nhật số lượng mới
                var item = ShoppingCartHelper.GetCartItem(productId);
                if (item != null)
                {
                    ShoppingCartHelper.UpdateItemInCart(productId, quantity, item.SalePrice);
                }
            }

            // Xong xuôi thì load lại trang Giỏ hàng
            return RedirectToAction("Index");
        }
    }
}