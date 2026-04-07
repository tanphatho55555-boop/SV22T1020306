using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020306.Admin;
using SV22T1020306.BussinessLayers;

namespace SV22T1020306.Admin.Controllers
{
    [Authorize] // Yêu cầu phải đăng nhập mới được dùng các hàm trong Controller này
    public class AccountController : Controller
    {
        /// <summary>
        /// Giao diện đăng nhập
        /// </summary>
        [AllowAnonymous] // QUAN TRỌNG: Phải có dòng này thì người dùng chưa đăng nhập mới vào được trang Login!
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

            // BẬT MÃ HÓA MD5 LÊN (Vì trong SQL của bạn mật khẩu đang bị mã hóa)
            password = CryptHelper.HashMD5(password);

            // ==========================================
            // KẾT NỐI DỮ LIỆU THẬT VỚI DATABASE
            // ==========================================
            var userAccount = await SV22T1020306.BussinessLayers.SecurityDataService.Authorize(UserTypes.Employee, username, password);

            if (userAccount == null)
            {
                ModelState.AddModelError("Error", "Đăng nhập thất bại. Sai Email hoặc mật khẩu!");
                return View();
            }

            // Đổ dữ liệu từ cái khuôn UserAccount sang giấy chứng nhận WebUserData
            // (Đã sửa lại tên biến khớp 100% với file UserAccount.cs của bạn)
            var userData = new WebUserData()
            {
                UserId = userAccount.UserId,
                UserName = userAccount.UserName, // Thường sẽ gán bằng Email
                DisplayName = userAccount.DisplayName,
                Email = userAccount.Email,
                Photo = userAccount.Photo,
                Roles = userAccount.RoleNames?.Split(',').ToList() ?? new List<string>()
            };

            // Thiết lập phiên đăng nhập (Cấp giấy chứng nhận)
            await HttpContext.SignInAsync
            (
                CookieAuthenticationDefaults.AuthenticationScheme,
                userData.CreatePrincipal()
            );

            // Đăng nhập thành công thì đưa về trang chủ
            return RedirectToAction("Index", "Home");
        }

        /// <summary>
        /// Mở giao diện đổi mật khẩu
        /// </summary>
        [HttpGet]
        public IActionResult ChangePassword()
        {
            return View();
        }

        /// <summary>
        /// Xử lý đổi mật khẩu
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> ChangePassword(string oldPassword, string newPassword, string confirmPassword)
        {
            if (string.IsNullOrWhiteSpace(oldPassword) || string.IsNullOrWhiteSpace(newPassword) || string.IsNullOrWhiteSpace(confirmPassword))
            {
                ModelState.AddModelError("Error", "Vui lòng nhập đầy đủ thông tin!");
                return View();
            }

            if (newPassword != confirmPassword)
            {
                ModelState.AddModelError("Error", "Mật khẩu xác nhận không khớp!");
                return View();
            }

            var userData = User.GetUserData();
            if (userData == null) return RedirectToAction("Login");

            // ================================================================
            // BÍ KÍP Ở ĐÂY: Mã hóa MD5 mật khẩu mới trước khi cất vào Database
            // ================================================================
            string hashedNewPassword = CryptHelper.HashMD5(newPassword);

            // Truyền cái mật khẩu ĐÃ MÃ HÓA vào Service
            bool isSuccess = await SV22T1020306.BussinessLayers.SecurityDataService.ChangePassword(UserTypes.Employee, userData.UserName, hashedNewPassword);

            if (isSuccess)
            {
                return RedirectToAction("Logout");
            }

            ModelState.AddModelError("Error", "Đổi mật khẩu thất bại!");
            return View();
        }

        public async Task<IActionResult> Logout()
        {
            HttpContext.Session.Clear();
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login");
        }

        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}