
using SV22T1020306.Admin;
using SV22T1020306.Models.Sales;


namespace SV22T1020306.Admin
{
    /// Lop cung cap chuc nang xu li tren gio hang
    /// Gio hang dc luu trong session 
    public class ShoppingCartHelper
    {
        /// <summary>
        private const string CART = "ShoppingCart";
        /// lay gio hang tu session
        public static List<OrderDetailViewInfo> GetShoppingCart()
        {
            var cart = ApplicationContext.GetSessionData<List<OrderDetailViewInfo>>(CART);
            if (cart == null)
            {
                cart = new List<OrderDetailViewInfo>();
                ApplicationContext.SetSessionData(CART, cart);
            }
            return cart;
        }
        /// lay thong tin 1 mat hang tu gio hang
        public static OrderDetailViewInfo GetCartItem(int productID)
        {
            var cart = GetShoppingCart();
            var item = cart.Find(m => m.ProductID == productID);
            return item;
        }
        /// Them hang vao gio
        public static void AddItemToCart(OrderDetailViewInfo item)
        {
            var cart = GetShoppingCart();
            var existItem = cart.Find(m => m.ProductID == item.ProductID);
            if (existItem == null)
            {
                cart.Add(item);
            }
            else
            {
                existItem.Quantity += item.Quantity;
                existItem.SalePrice = item.SalePrice;
            }
            ApplicationContext.SetSessionData(CART, cart);
        }
        /// xoa mat hang ra khoi gio hang
        public static void RemoveItemFromCart(int productID)
        {
            var cart = GetShoppingCart();
            int index = cart.FindIndex(m => m.ProductID == productID);
            if (index >= 0)
            {
                cart.RemoveAt(index);
                ApplicationContext.SetSessionData(CART, cart);
            }
        }
        /// xoa toan bo gio hang
        public static void ClearCart()
        {
            var newCart = new List<OrderDetailViewInfo>();
            ApplicationContext.SetSessionData(CART, newCart);
        }

        /// <summary>
        /// Cập nhật số lượng và giá của một mặt hàng trong giỏ
        /// </summary>
        public static void UpdateItemInCart(int productId, int quantity, decimal salePrice)
        {
            // 1. Lấy giỏ hàng hiện tại ra (đang nằm trong Session)
            var cart = GetShoppingCart();

            // 2. Tìm xem cái mặt hàng cần sửa có nằm trong giỏ không
            var item = cart.FirstOrDefault(p => p.ProductID == productId);

            // 3. Nếu tìm thấy (item khác null) thì tiến hành cập nhật
            if (item != null)
            {
                item.Quantity = quantity;
                item.SalePrice = salePrice;
            }
            // 4. BƯỚC QUAN TRỌNG NHẤT: Lưu ngược cái giỏ hàng mới đè lại vào Session
            // (Lưu ý: Chữ "SHOPPING_CART" này bạn đổi lại cho đúng với cái Tên Session mà bạn đang khai báo ở đầu file nhé)
            ApplicationContext.SetSessionData(CART, cart);
        }

    }
}