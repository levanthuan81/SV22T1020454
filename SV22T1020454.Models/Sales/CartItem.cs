namespace SV22T1020454.Models.Sales
{
    /// <summary>
    /// Mặt hàng trong giỏ hàng
    /// </summary>
    public class CartItem
    {
        /// <summary>
        /// Mã mặt hàng
        /// </summary>
        public int ProductID { get; set; }

        /// <summary>
        /// Tên mặt hàng
        /// </summary>
        public string ProductName { get; set; } = "";

        /// <summary>
        /// Đơn vị tính
        /// </summary>
        public string Unit { get; set; } = "";

        /// <summary>
        /// Giá bán
        /// </summary>
        public decimal SalePrice { get; set; }

        /// <summary>
        /// Số lượng
        /// </summary>
        public int Quantity { get; set; }

        /// <summary>
        /// Tên file ảnh
        /// </summary>
        public string Photo { get; set; } = "";

        /// <summary>
        /// Thành tiền
        /// </summary>
        public decimal TotalPrice => Quantity * SalePrice;
    }
}