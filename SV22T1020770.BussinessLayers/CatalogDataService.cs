using SV22T1020770.DataLayers.Interfaces;
using SV22T1020770.DataLayers.SQLServer;
using SV22T1020770.Models.Catalog;
using SV22T1020770.Models.Common;

namespace SV22T1020770.BussinessLayers
{
    public static class CatalogDataService
    {
        private static readonly IProductRepository productDB;
        private static readonly IGenericRepository<Category> categoryDB;

        static CatalogDataService()
        {
            productDB = new ProductRepository(Configuration.ConnectionString);
            categoryDB = new CategoryRepository(Configuration.ConnectionString);
        }

        // ========================================================
        // 1. LOẠI HÀNG (CATEGORY) - Giữ nguyên như cũ
        // ========================================================
        public static async Task<PagedResult<Category>> ListCategories(PaginationSearchInput input) => await categoryDB.ListAsync(input);
        public static async Task<Category?> GetCategory(int categoryID) => categoryID > 0 ? await categoryDB.GetAsync(categoryID) : null;
        public static async Task<int> AddCategory(Category data) => await categoryDB.AddAsync(data);
        public static async Task<bool> UpdateCategory(Category data) => await categoryDB.UpdateAsync(data);
        public static async Task<bool> DeleteCategory(int categoryID) => await categoryDB.IsUsed(categoryID) ? false : await categoryDB.DeleteAsync(categoryID);

        // ========================================================
        // 2. MẶT HÀNG (PRODUCT)
        // ========================================================
        public static async Task<PagedResult<Product>> ListProducts(ProductSearchInput input) => await productDB.ListAsync(input);
        public static async Task<Product?> GetProduct(int productID) =>  productID > 0 ? await productDB.GetAsync(productID) : null;
        public static async Task<int> AddProduct(Product data) => await productDB.AddAsync(data);
        public static async Task<bool> UpdateProduct(Product data) => await productDB.UpdateAsync(data);
        public static async Task<bool> DeleteProduct(int productID) => await productDB.IsUsedAsync(productID) ? false : await productDB.DeleteAsync(productID);

        // ========================================================
        // 3. THƯ VIỆN ẢNH (PRODUCT PHOTOS) - BỔ SUNG ĐẦY ĐỦ
        // ========================================================
        public static async Task<List<ProductPhoto>> ListPhotos(int productID) => await productDB.ListPhotoAsync(productID);
        public static async Task<ProductPhoto?> GetPhoto(long photoID) => await productDB.GetPhotoAsync(photoID);
        public static async Task<long> AddPhoto(ProductPhoto data) => await productDB.AddPhotoAsync(data);
        public static async Task<bool> UpdatePhoto(ProductPhoto data) => await productDB.UpdatePhotoAsync(data);
        public static async Task<bool> DeletePhoto(long photoID) => await productDB.DeletePhotoAsync(photoID);

        // ========================================================
        // 4. THUỘC TÍNH (PRODUCT ATTRIBUTES) - BỔ SUNG ĐẦY ĐỦ
        // ========================================================
        public static async Task<List<ProductAttribute>> ListAttributes(int productID) => await productDB.ListAttributesAsync(productID);
        public static async Task<ProductAttribute?> GetAttribute(long attributeID) => await productDB.GetAttributeAsync(attributeID);
        public static async Task<long> AddAttribute(ProductAttribute data) => await productDB.AddAttributeAsync(data);
        public static async Task<bool> UpdateAttribute(ProductAttribute data) => await productDB.UpdateAttributeAsync(data);
        public static async Task<bool> DeleteAttribute(long attributeID) => await productDB.DeleteAttributeAsync(attributeID);
    }
}