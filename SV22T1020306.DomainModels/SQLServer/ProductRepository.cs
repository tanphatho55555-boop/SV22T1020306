using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020306.DataLayers.Interfaces;
using SV22T1020306.Models.Catalog;
using SV22T1020306.Models.Common;


namespace SV22T1020306.DataLayers.SQLServer
{
    public class ProductRepository : IProductRepository
    {
        private readonly string _connectionString;

        public ProductRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        // ========================================================
        // 1. QUẢN LÝ THÔNG TIN MẶT HÀNG (PRODUCTS)
        // ========================================================

        public async Task<int> AddAsync(Product data)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                INSERT INTO Products (ProductName, ProductDescription, SupplierID, CategoryID, Unit, Price, Photo, IsSelling)
                VALUES (@ProductName, @ProductDescription, @SupplierID, @CategoryID, @Unit, @Price, @Photo, @IsSelling);
                SELECT SCOPE_IDENTITY();";
            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        public async Task<bool> DeleteAsync(int productID)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = "DELETE FROM Products WHERE ProductID = @ProductID";
            var result = await connection.ExecuteAsync(sql, new { ProductID = productID });
            return result > 0;
        }

        public async Task<Product?> GetAsync(int productID)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = "SELECT * FROM Products WHERE ProductID = @ProductID";
            return await connection.QueryFirstOrDefaultAsync<Product>(sql, new { ProductID = productID });
        }

        public async Task<bool> IsUsedAsync(int productID)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = "SELECT CASE WHEN EXISTS(SELECT 1 FROM OrderDetails WHERE ProductID = @ProductID) THEN 1 ELSE 0 END";
            return await connection.ExecuteScalarAsync<bool>(sql, new { ProductID = productID });
        }

        public async Task<PagedResult<Product>> ListAsync(ProductSearchInput input)
        {
            using var connection = new SqlConnection(_connectionString);
            string searchValue = $"%{input.SearchValue}%";

            string sqlData = @"
                SELECT * FROM (
                    SELECT *, ROW_NUMBER() OVER (ORDER BY ProductName) AS RowNumber
                    FROM Products
                    WHERE (@SearchValue = N'' OR ProductName LIKE @SearchValue)
                      AND (@CategoryID = 0 OR CategoryID = @CategoryID)
                      AND (@SupplierID = 0 OR SupplierID = @SupplierID)
                      AND (@MinPrice = 0 OR Price >= @MinPrice)
AND (@MaxPrice = 0 OR Price <= @MaxPrice)  
                ) AS t
                WHERE t.RowNumber BETWEEN (@Page - 1) * @PageSize + 1 AND @Page * @PageSize;";

            string sqlCount = @"
                SELECT COUNT(*) FROM Products 
                WHERE (@SearchValue = N'' OR ProductName LIKE @SearchValue)
                  AND (@CategoryID = 0 OR CategoryID = @CategoryID)
                  AND (@SupplierID = 0 OR SupplierID = @SupplierID)
                  AND (@MinPrice = 0 OR Price >= @MinPrice) 
                  AND (@MaxPrice = 0 OR Price <= @MaxPrice) ;";

            var data = await connection.QueryAsync<Product>(sqlData, new
            {
                SearchValue = searchValue,
                CategoryID = input.CategoryID,
                SupplierID = input.SupplierID,
                MinPrice = input.MinPrice,
                MaxPrice = input.MaxPrice,
                Page = input.Page,
                PageSize = input.PageSize
            });
            var count = await connection.ExecuteScalarAsync<int>(sqlCount, new
            {
                SearchValue = searchValue,
                CategoryID = input.CategoryID,
                SupplierID = input.SupplierID,
                MinPrice = input.MinPrice,
                MaxPrice = input.MaxPrice,
            });

            return new PagedResult<Product> { DataItems = data.ToList(), Page = input.Page, PageSize = input.PageSize, RowCount = count };
        }

        public async Task<bool> UpdateAsync(Product data)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                UPDATE Products 
                SET ProductName = @ProductName, ProductDescription = @ProductDescription, 
                    SupplierID = @SupplierID, CategoryID = @CategoryID, 
                    Unit = @Unit, Price = @Price, Photo = @Photo, IsSelling = @IsSelling
                WHERE ProductID = @ProductID";
            var result = await connection.ExecuteAsync(sql, data);
            return result > 0;
        }

        // ========================================================
        // 2. QUẢN LÝ THƯ VIỆN ẢNH (PRODUCT PHOTOS)
        // ========================================================

        public async Task<long> AddPhotoAsync(ProductPhoto data)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                INSERT INTO ProductPhotos (ProductID, Photo, Description, DisplayOrder, IsHidden)
                VALUES (@ProductID, @Photo, @Description, @DisplayOrder, @IsHidden);
                SELECT SCOPE_IDENTITY();";
            return await connection.ExecuteScalarAsync<long>(sql, data);
        }

        public async Task<bool> DeletePhotoAsync(long photoID)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = "DELETE FROM ProductPhotos WHERE PhotoID = @PhotoID";
            var result = await connection.ExecuteAsync(sql, new { PhotoID = photoID });
            return result > 0;
        }

        public async Task<ProductPhoto?> GetPhotoAsync(long photoID)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = "SELECT * FROM ProductPhotos WHERE PhotoID = @PhotoID";
            return await connection.QueryFirstOrDefaultAsync<ProductPhoto>(sql, new { PhotoID = photoID });
        }

        public async Task<List<ProductPhoto>> ListPhotoAsync(int productID)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = "SELECT * FROM ProductPhotos WHERE ProductID = @ProductID ORDER BY DisplayOrder";
            var data = await connection.QueryAsync<ProductPhoto>(sql, new { ProductID = productID });
            return data.ToList();
        }

        public async Task<bool> UpdatePhotoAsync(ProductPhoto data)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                UPDATE ProductPhotos 
                SET ProductID = @ProductID, Photo = @Photo, Description = @Description, 
                    DisplayOrder = @DisplayOrder, IsHidden = @IsHidden
                WHERE PhotoID = @PhotoID";
            var result = await connection.ExecuteAsync(sql, data);
            return result > 0;
        }

        // ========================================================
        // 3. QUẢN LÝ THUỘC TÍNH (PRODUCT ATTRIBUTES)
        // ========================================================

        public async Task<long> AddAttributeAsync(ProductAttribute data)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                INSERT INTO ProductAttributes (ProductID, AttributeName, AttributeValue, DisplayOrder)
                VALUES (@ProductID, @AttributeName, @AttributeValue, @DisplayOrder);
                SELECT SCOPE_IDENTITY();";
            return await connection.ExecuteScalarAsync<long>(sql, data);
        }

        public async Task<bool> DeleteAttributeAsync(long attributeID)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = "DELETE FROM ProductAttributes WHERE AttributeID = @AttributeID";
            var result = await connection.ExecuteAsync(sql, new { AttributeID = attributeID });
            return result > 0;
        }

        public async Task<ProductAttribute?> GetAttributeAsync(long attributeID)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = "SELECT * FROM ProductAttributes WHERE AttributeID = @AttributeID";
            return await connection.QueryFirstOrDefaultAsync<ProductAttribute>(sql, new { AttributeID = attributeID });
        }

        public async Task<List<ProductAttribute>> ListAttributesAsync(int productID)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = "SELECT * FROM ProductAttributes WHERE ProductID = @ProductID ORDER BY DisplayOrder";
            var data = await connection.QueryAsync<ProductAttribute>(sql, new { ProductID = productID });
            return data.ToList();
        }

        public async Task<bool> UpdateAttributeAsync(ProductAttribute data)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                UPDATE ProductAttributes 
                SET ProductID = @ProductID, AttributeName = @AttributeName, 
                    AttributeValue = @AttributeValue, DisplayOrder = @DisplayOrder
                WHERE AttributeID = @AttributeID";
            var result = await connection.ExecuteAsync(sql, data);
            return result > 0;
        }
    }
}