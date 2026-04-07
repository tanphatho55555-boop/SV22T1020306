
using SV22T1020306.DataLayers.Interfaces;
using SV22T1020306.DataLayers.SQLServer;
using SV22T1020306.Models.Security;


namespace SV22T1020306.BussinessLayers
{
    public static class SecurityRepository
    {
        // Khai báo đối tượng thuộc tầng DataLayer chuyên xử lý tài khoản nhân viên
        private static readonly IUserAccountRepository employeeAccountDB;

        /// <summary>
        /// Constructor tĩnh: Tự động chạy 1 lần khi ứng dụng khởi động
        /// </summary>
        static SecurityRepository()
        {
            // Giả sử bạn có một lớp cấu hình riêng, ví dụ AppSettings, hoặc bạn cần truyền chuỗi kết nối vào đây.
            // Thay thế Configuration.Connectionstring bằng chuỗi kết nối thực tế hoặc cách lấy cấu hình đúng.
            string connectionString = "your-connection-string-here"; // Thay thế bằng giá trị thực tế
            employeeAccountDB = new EmployeeAccountRepository(connectionString);
        }

        /// <summary>
        /// Kiểm tra thông tin đăng nhập của người dùng (Nhân viên)
        /// Trả về thông tin UserAccount nếu đúng, trả về null nếu sai
        /// </summary>
        /// <param name="userName">Tên đăng nhập (Email)</param>
        /// <param name="password">Mật khẩu</param>
        public static async Task<UserAccount?> AuthorizeAsync(string userName, string password)
        {
            // Gọi xuống tầng DataLayer để kiểm tra trong Database
            return await employeeAccountDB.AuthorizeAsync(userName, password);
        }

        /// <summary>
        /// Đổi mật khẩu của người dùng
        /// </summary>
        /// <param name="userName">Tên đăng nhập (Email)</param>
        /// <param name="oldPassword">Mật khẩu cũ</param>
        /// <param name="newPassword">Mật khẩu mới</param>
        public static async Task<bool> ChangePasswordAsync(string userName, string Password)
        {
            // Gọi xuống tầng DataLayer để thực thi câu lệnh UPDATE
            return await employeeAccountDB.ChangePasswordAsync(userName, Password);
        }
    }
}