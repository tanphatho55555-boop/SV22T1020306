using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020306.BussinessLayers;
using SV22T1020306.Models.Partner;

namespace SV22T1020306.Shop.Controllers
{
    [Authorize]
    public class AccountController : Controller
    {
        /// <summary>
        /// Giao diện đăng nhập
        /// </summary>
        [AllowAnonymous]
        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        [AllowAnonymous]
        [HttpPost]
        public async Task<IActionResult> Login(string username, string password)
        {
            ViewBag.UserName = username;
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError("Error", "Vui lòng nhập đủ Email và mật khẩu!");
                return View();
            }

            // BẬT MÃ HÓA MD5 LÊN
            password = CryptHelper.HashMD5(password);

            var userAccount = await SecurityDataService.Authorize(UserTypes.Customer, username, password);

            if (userAccount == null)
            {
                ModelState.AddModelError("Error", "Đăng nhập thất bại. Sai Email hoặc mật khẩu!");
                return View();
            }

            // ==========================================
            // BẢN VÁ LỖI: LẤY ĐÚNG TÊN KHÁCH HÀNG TỪ DB
            // ==========================================
            string finalDisplayName = userAccount.DisplayName; // Mặc định lấy theo hàm của thầy

            try
            {
                // Móc thẻ khách hàng dưới DB lên để lấy đúng CustomerName
                int customerId = int.Parse(userAccount.UserId);
                var customerInfo = await PartnerDataService.GetCustomerAsync(customerId);
                if (customerInfo != null && !string.IsNullOrWhiteSpace(customerInfo.CustomerName))
                {
                    finalDisplayName = customerInfo.CustomerName; // Ghi đè tên chuẩn vào
                }
            }
            catch
            {
                // Bọc try-catch để lỡ có lỗi thì web vẫn không bị crash
            }

            // Nếu vẫn rỗng thì lấy Email hiển thị tạm
            if (string.IsNullOrWhiteSpace(finalDisplayName))
            {
                finalDisplayName = userAccount.Email;
            }
            // ==========================================

            var userData = new WebUserData()
            {
                UserId = userAccount.UserId,
                UserName = userAccount.UserName,
                DisplayName = finalDisplayName, // <--- Đã nhét tên chuẩn vào Cookie
                Email = userAccount.Email,
                Photo = userAccount.Photo,
                Roles = userAccount.RoleNames?.Split(',').ToList() ?? new List<string>()
            };

            await HttpContext.SignInAsync
            (
                CookieAuthenticationDefaults.AuthenticationScheme,
                userData.CreatePrincipal()
            );

            return RedirectToAction("Index", "Home");
        }

        public async Task<IActionResult> Logout()
        {
            HttpContext.Session.Clear();
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Index", "Home");
        }

        [AllowAnonymous]
        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [AllowAnonymous]
        [HttpPost]
        public async Task<IActionResult> Register(Customer data, string confirmPassword)
        {
            if (string.IsNullOrWhiteSpace(data.CustomerName))
                ModelState.AddModelError("CustomerName", "Vui lòng nhập tên của bạn");
            if (string.IsNullOrWhiteSpace(data.Email))
                ModelState.AddModelError("Email", "Vui lòng nhập Email để đăng nhập");
            if (string.IsNullOrWhiteSpace(data.Password))
                ModelState.AddModelError("Password", "Vui lòng tạo mật khẩu");

            if (data.Password != confirmPassword)
                ModelState.AddModelError("confirmPassword", "Mật khẩu xác nhận không khớp!");

            bool isEmailValid = await PartnerDataService.ValidatelCustomerEmailAsync(data.Email);
            if (!isEmailValid)
            {
                ModelState.AddModelError("Email", "Email này đã được sử dụng! Vui lòng dùng Email khác.");
            }

            if (!ModelState.IsValid)
                return View(data);

            try
            {
                if (string.IsNullOrEmpty(data.ContactName)) data.ContactName = data.CustomerName;
                if (string.IsNullOrEmpty(data.Province)) data.Province = "Thừa Thiên Huế";
                if (string.IsNullOrEmpty(data.Address)) data.Address = "";
                if (string.IsNullOrEmpty(data.Phone)) data.Phone = "";
                data.IsLocked = false;
                data.Password = CryptHelper.HashMD5(data.Password);

                int id = await PartnerDataService.AddCustomerAsync(data);

                if (id > 0)
                {
                    return RedirectToAction("Login");
                }
                else
                {
                    ModelState.AddModelError("Email", "Email này đã được sử dụng! Vui lòng dùng Email khác.");
                    return View(data);
                }
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("Error", "Lỗi hệ thống: " + ex.Message);
                return View(data);
            }
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var userData = User.GetUserData();
            int customerId = int.Parse(userData.UserId);
            var customer = await PartnerDataService.GetCustomerAsync(customerId);
            return View(customer);
        }
        
        [Authorize]
        [HttpGet]
        public IActionResult ChangePassword()
        {
            return View();
        }

        [Authorize]
        [HttpPost]
        public async Task<IActionResult> UpdateProfile(Customer data)
        {
            var userData = User.GetUserData();
            data.CustomerID = int.Parse(userData.UserId);

            // BẢN VÁ LỖI: Lấy UserName gán vào Email (Vì thẻ chứng nhận lưu Email ở biến UserName)
            data.Email = userData.UserName;

            data.IsLocked = false;

            bool result = await PartnerDataService.UpdateCustomerAsync(data);

            if (result)
            {
                var userData2 = User.GetUserData();
                userData2.DisplayName = data.CustomerName;

                await HttpContext.SignInAsync(
                    Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme,
                    userData2.CreatePrincipal()
                );

                TempData["SuccessMessage"] = "Cập nhật thông tin thành công!";
            }

            return RedirectToAction("Profile");
        }

        [Authorize]
        [HttpPost]
        public async Task<IActionResult> ChangePassword(string oldPassword, string newPassword, string confirmNewPassword)
        {
            var userData = User.GetUserData();
            int customerId = int.Parse(userData.UserId);

            if (string.IsNullOrEmpty(oldPassword) || string.IsNullOrEmpty(newPassword) || string.IsNullOrEmpty(confirmNewPassword))
            {
                TempData["ErrorPassword"] = "Vui lòng nhập đầy đủ các ô mật khẩu!";
                return RedirectToAction("Profile");
            }

            if (newPassword != confirmNewPassword)
            {
                TempData["ErrorPassword"] = "Mật khẩu xác nhận không khớp!";
                return RedirectToAction("Profile");
            }

            var customer = await PartnerDataService.GetCustomerAsync(customerId);

            string hashedOldPassword = CryptHelper.HashMD5(oldPassword);
            if (customer.Password != hashedOldPassword)
            {
                TempData["ErrorPassword"] = "Mật khẩu cũ không chính xác!";
                return RedirectToAction("Profile");
            }

            string hashedNewPassword = CryptHelper.HashMD5(newPassword);
            bool result = await PartnerDataService.ChangePasswordAsync(hashedNewPassword, customerId);

            if (result)
                TempData["SuccessPassword"] = "Đổi mật khẩu thành công! Lần sau hãy đăng nhập bằng mật khẩu mới nhé.";
            else
                TempData["ErrorPassword"] = "Đổi mật khẩu thất bại, lỗi hệ thống.";

            return RedirectToAction("Profile");
        }
    }
}