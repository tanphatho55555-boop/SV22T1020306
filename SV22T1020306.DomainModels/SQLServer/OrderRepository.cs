using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020306.DataLayers.Interfaces;
using SV22T1020306.Models.Common;
using SV22T1020306.Models.Sales;

namespace SV22T1020306.DataLayers.SQLServer
{
    public class OrderRepository : IOrderRepository
    {
        private readonly string _connectionString;

        public OrderRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        // =========================================================
        // 1. QUẢN LÝ THÔNG TIN CHUNG CỦA ĐƠN HÀNG (ORDERS)
        // =========================================================

        public async Task<int> AddAsync(Order data)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                INSERT INTO Orders (CustomerID, OrderTime, DeliveryProvince, DeliveryAddress, EmployeeID, Status)
                VALUES (@CustomerID, @OrderTime, @DeliveryProvince, @DeliveryAddress, @EmployeeID, @Status);
                SELECT SCOPE_IDENTITY();";
            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        public async Task<bool> DeleteAsync(int orderID)
        {
            using var connection = new SqlConnection(_connectionString);
            // Xóa chi tiết đơn hàng trước khi xóa đơn hàng để tránh lỗi khóa ngoại
            string sql = @"
                DELETE FROM OrderDetails WHERE OrderID = @OrderID;
                DELETE FROM Orders WHERE OrderID = @OrderID;";
            var result = await connection.ExecuteAsync(sql, new { OrderID = orderID });
            return result > 0;
        }

        public async Task<OrderViewInfo?> GetAsync(int orderID)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                SELECT o.*, 
                       c.CustomerName, c.ContactName AS CustomerContactName, c.Address AS CustomerAddress, c.Phone AS CustomerPhone, c.Email AS CustomerEmail,
                       e.FullName AS EmployeeName,
                       s.ShipperName, s.Phone AS ShipperPhone
                FROM Orders o
                LEFT JOIN Customers c ON o.CustomerID = c.CustomerID
                LEFT JOIN Employees e ON o.EmployeeID = e.EmployeeID
                LEFT JOIN Shippers s ON o.ShipperID = s.ShipperID
                WHERE o.OrderID = @OrderID";
            return await connection.QueryFirstOrDefaultAsync<OrderViewInfo>(sql, new { OrderID = orderID });
        }

        public async Task<PagedResult<OrderViewInfo>> ListAsync(OrderSearchInput input)
        {
            using var connection = new SqlConnection(_connectionString);

            // 1. Phân trang an toàn
            int page = input.Page <= 0 ? 1 : input.Page;
            int pageSize = input.PageSize <= 0 ? 30 : input.PageSize;
            // 2. Chống bẫy Null cho các biến
            string searchValue = string.IsNullOrWhiteSpace(input.SearchValue) ? "" : input.SearchValue;
            int status = (int)input.Status;

            // Ép CustomerID về 0 nếu bị rỗng (Đây là thủ phạm nãy giờ)
            int customerId = 0;
            try { customerId = Convert.ToInt32(input.CustomerID); } catch { }

            // 3. Xử lý ngày tháng an toàn
            DateTime? fromDate = null;
            DateTime? toDate = null;
            try
            {
                if (!string.IsNullOrWhiteSpace(input.DateFrom?.ToString()))
                    fromDate = Convert.ToDateTime(input.DateFrom);

                if (!string.IsNullOrWhiteSpace(input.DateTo?.ToString()))
                {
                    toDate = Convert.ToDateTime(input.DateTo);
                    toDate = toDate.Value.Date.AddHours(23).AddMinutes(59).AddSeconds(59);
                }
            }
            catch { }

            // 4. CÂU LỆNH SQL ĐƯỢC BỌC THÉP BẰNG ISNULL()
            string sqlData = @"
        SELECT *
        FROM
        (
            SELECT o.*, 
                   c.CustomerName, c.ContactName AS CustomerContactName, c.Address AS CustomerAddress, c.Phone AS CustomerPhone, c.Email AS CustomerEmail,
                   e.FullName AS EmployeeName,
                   s.ShipperName, s.Phone AS ShipperPhone,
                   ROW_NUMBER() OVER(ORDER BY o.OrderID DESC) AS RowNumber
            FROM Orders o
            LEFT JOIN Customers c ON o.CustomerID = c.CustomerID
            LEFT JOIN Employees e ON o.EmployeeID = e.EmployeeID
            LEFT JOIN Shippers s ON o.ShipperID = s.ShipperID
            WHERE (ISNULL(@Status, 0) = 0 OR o.Status = @Status)
              AND (@DateFrom IS NULL OR o.OrderTime >= @DateFrom)
              AND (@DateTo IS NULL OR o.OrderTime <= @DateTo)
              AND (ISNULL(@SearchValue, N'') = N'' OR c.CustomerName LIKE N'%' + @SearchValue + N'%')
              AND (ISNULL(@CustomerID, 0) = 0 OR o.CustomerID = @CustomerID) 
        ) AS t
        WHERE t.RowNumber BETWEEN (@Page - 1) * @PageSize + 1 AND @Page * @PageSize;";

            string sqlCount = @"
        SELECT COUNT(*) 
        FROM Orders o
        LEFT JOIN Customers c ON o.CustomerID = c.CustomerID
        WHERE (ISNULL(@Status, 0) = 0 OR o.Status = @Status)
          AND (@DateFrom IS NULL OR o.OrderTime >= @DateFrom)
          AND (@DateTo IS NULL OR o.OrderTime <= @DateTo)
          AND (ISNULL(@SearchValue, N'') = N'' OR c.CustomerName LIKE N'%' + @SearchValue + N'%')
          AND (ISNULL(@CustomerID, 0) = 0 OR o.CustomerID = @CustomerID);";

            // 5. Gọi Dapper
            var data = await connection.QueryAsync<OrderViewInfo>(sqlData, new
            {
                Status = status,
                DateFrom = fromDate,
                DateTo = toDate,
                SearchValue = searchValue,
                Page = page,
                PageSize = pageSize,
                CustomerID = customerId
            });

            var count = await connection.ExecuteScalarAsync<int>(sqlCount, new
            {
                Status = status,
                DateFrom = fromDate,
                DateTo = toDate,
                SearchValue = searchValue,
                CustomerID = customerId
            });

            return new PagedResult<OrderViewInfo>
            {
                DataItems = data.ToList(),
                Page = page,
                PageSize = pageSize,
                RowCount = count
            };
        }

        public async Task<bool> UpdateAsync(Order data)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                UPDATE Orders 
                SET CustomerID = @CustomerID, OrderTime = @OrderTime, DeliveryProvince = @DeliveryProvince, 
                    DeliveryAddress = @DeliveryAddress, EmployeeID = @EmployeeID, AcceptTime = @AcceptTime, 
                    ShipperID = @ShipperID, ShippedTime = @ShippedTime, FinishedTime = @FinishedTime, Status = @Status
                WHERE OrderID = @OrderID";
            var result = await connection.ExecuteAsync(sql, data);
            return result > 0;
        }

        // =========================================================
        // 2. QUẢN LÝ CHI TIẾT ĐƠN HÀNG (ORDER DETAILS)
        // =========================================================

        public async Task<bool> AddDetailAsync(OrderDetail data)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                INSERT INTO OrderDetails (OrderID, ProductID, Quantity, SalePrice)
                VALUES (@OrderID, @ProductID, @Quantity, @SalePrice)";
            var result = await connection.ExecuteAsync(sql, data);
            return result > 0;
        }

        public async Task<bool> DeleteDetailAsync(int orderID, int productID)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = "DELETE FROM OrderDetails WHERE OrderID = @OrderID AND ProductID = @ProductID";
            var result = await connection.ExecuteAsync(sql, new { OrderID = orderID, ProductID = productID });
            return result > 0;
        }

        public async Task<OrderDetailViewInfo?> GetDetailAsync(int orderID, int productID)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                SELECT od.*, p.ProductName, p.Photo, p.Unit
                FROM OrderDetails od
                JOIN Products p ON od.ProductID = p.ProductID
                WHERE od.OrderID = @OrderID AND od.ProductID = @ProductID";
            return await connection.QueryFirstOrDefaultAsync<OrderDetailViewInfo>(sql, new { OrderID = orderID, ProductID = productID });
        }

        public async Task<List<OrderDetailViewInfo>> ListDetailsAsync(int orderID)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                SELECT od.*, p.ProductName, p.Photo, p.Unit
                FROM OrderDetails od
                JOIN Products p ON od.ProductID = p.ProductID
                WHERE od.OrderID = @OrderID";
            var data = await connection.QueryAsync<OrderDetailViewInfo>(sql, new { OrderID = orderID });
            return data.ToList();
        }

        public async Task<bool> UpdateDetailAsync(OrderDetail data)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                UPDATE OrderDetails 
                SET Quantity = @Quantity, SalePrice = @SalePrice
                WHERE OrderID = @OrderID AND ProductID = @ProductID";
            var result = await connection.ExecuteAsync(sql, data);
            return result > 0;
        }

        public async Task<int> InitOrderAsync(Order data, IEnumerable<OrderDetail> details)
        {
            int orderId = 0;
            using var connection = new SqlConnection(_connectionString);
            connection.Open();
            {
                // Dùng Transaction để đảm bảo: Nếu lỗi 1 chỗ thì HỦY TOÀN BỘ, không bị lưu rác
                using (var transaction = connection.BeginTransaction())
                {
                    try
                    {
                        // ==========================================
                        // 1. LƯU THÔNG TIN CHUNG CỦA ĐƠN HÀNG
                        // ==========================================
                        var sqlOrder = @"
                            INSERT INTO Orders(CustomerID, OrderTime, DeliveryProvince, DeliveryAddress, EmployeeID, Status)
                            VALUES(@CustomerID, @OrderTime, @DeliveryProvince, @DeliveryAddress, @EmployeeID, @Status);
                            
                            SELECT SCOPE_IDENTITY();"; // Lệnh lấy mã ID (OrderID) tự động tăng vừa được tạo ra

                        // Thực thi và gán mã đơn hàng vừa tạo vào biến orderId
                        orderId = await connection.ExecuteScalarAsync<int>(sqlOrder, data, transaction: transaction);

                        // ==========================================
                        // 2. LƯU TỪNG MẶT HÀNG VÀO BẢNG CHI TIẾT
                        // ==========================================
                        if (orderId > 0)
                        {
                            var sqlDetail = @"
                                INSERT INTO OrderDetails(OrderID, ProductID, Quantity, SalePrice)
VALUES(@OrderID, @ProductID, @Quantity, @SalePrice)";

                            foreach (var item in details)
                            {
                                // Gán cái OrderID vừa sinh ra ở Bước 1 vào từng món hàng
                                item.OrderID = orderId;

                                // Thực thi lệnh Insert cho từng món
                                await connection.ExecuteAsync(sqlDetail, item, transaction: transaction);
                            }
                        }

                        // ==========================================
                        // 3. THÀNH CÔNG -> LƯU VĨNH VIỄN VÀO DB
                        // ==========================================
                        transaction.Commit();
                    }
                    catch (Exception ex)
                    {
                        // NẾU LỖI -> QUAY XE, HỦY BỎ TẤT CẢ
                        transaction.Rollback();
                        orderId = 0;

                        // Bạn có thể dùng đoạn này để xem lỗi nếu bị sập ngầm:
                        // Console.WriteLine(ex.Message); 
                    }
                }
            }

            return orderId;
        }

        /// lay danh sach mat hang theo khach hang
        public async Task<PagedResult<Order>> ListOrdersByCustomerAsync(int customerID)
        {
            using var connection = new SqlConnection(_connectionString);

            // 1. Lấy danh sách đơn hàng
            string sqlData = @"SELECT * FROM Orders 
                       WHERE CustomerID = @CustomerID 
                       ORDER BY OrderTime DESC";
            var data = await connection.QueryAsync<Order>(sqlData, new { CustomerID = customerID });

            // 2. Đếm tổng số đơn hàng (Để hiện thông tin phân trang)
            string sqlCount = "SELECT COUNT(*) FROM Orders WHERE CustomerID = @CustomerID";
            var count = await connection.ExecuteScalarAsync<int>(sqlCount, new { CustomerID = customerID });

            // 3. ĐÓNG GÓI VÀO HỘP PAGEDRESULT
            return new PagedResult<Order>
            {
                DataItems = data.ToList(),
                Page = 1,          // Tạm thời coi như trang 1
                PageSize = count,  // Hiện tất cả trên 1 trang
                RowCount = count   // Tổng số dòng trong DB
            };
        }
    }
}
