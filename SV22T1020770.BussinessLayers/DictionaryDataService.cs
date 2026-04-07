using SV22T1020770.DataLayers.Interfaces;
using SV22T1020770.DataLayers.SQLServer;
using SV22T1020770.Models;
using SV22T1020770.Models.Catalog;
using SV22T1020770.Models.DataDictionary;

namespace SV22T1020770.BussinessLayers
{
    public static class DictionaryDataService
    {
        private static readonly IDataDictionaryRepository<Category> categoryDB;
        private static readonly IDataDictionaryRepository<Province> provinceDB;

        static DictionaryDataService()
        {
            categoryDB = new CategoryRepository(Configuration.ConnectionString);
            provinceDB = new ProvinceRepository(Configuration.ConnectionString);
        }

        /// <summary>
        /// Lấy danh sách toàn bộ loại hàng (không phân trang)
        /// </summary>
        public static List<Category> ListCategories()
        {
            return categoryDB.ListAsync().Result;
        }

        /// <summary>
        /// Lấy danh sách toàn bộ tỉnh thành
        /// </summary>
        public static List<Province> ListProvinces()
        {
            return provinceDB.ListAsync().Result;
        }
    }
}