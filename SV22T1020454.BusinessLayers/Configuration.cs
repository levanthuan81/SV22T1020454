using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SV22T1020454.BusinessLayers
{
    /// <summary>
    /// Lưu giữ các thông tin cấu hình sử sụng trong BusinessLayers
    /// </summary>
    public static class Configuration
    {
        private static string _connectionString ="";
        /// <summary>
        /// Khởi tạo các cấu hình cho BusinessLayers
        /// (Hàm này được gọi trước khi chạy ứng dụng)
        /// </summary>
        /// <param name="connectionString"></param>
        public static void Initialize(string connectionString)
        {
            _connectionString = connectionString;
        }
        /// <summary>
        /// Lấy chuỗi tham số kết nối đến CSDL
        /// </summary>
        public static string ConnectionString => _connectionString;
    }
}
