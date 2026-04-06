using SV22T1020454.DataLayers.Interfaces;
using SV22T1020454.DataLayers.SQLServer;
using SV22T1020454.Models.Common;
using SV22T1020454.Models.DataDictionary;
using SV22T1020454.Models.Sales;

namespace SV22T1020454.BusinessLayers
{
    /// <summary>
    /// Cung cấp các chức năng xử lý dữ liệu liên quan đến bán hàng
    /// bao gồm: đơn hàng (Order) và chi tiết đơn hàng (OrderDetail).
    /// </summary>
    public static class SalesDataService
    {
        private static readonly IOrderRepository orderDB;

        /// <summary>
        /// Constructor
        /// </summary>
        static SalesDataService()
        {
            orderDB = new OrderRepository(Configuration.ConnectionString);
        }

        #region Order

        /// <summary>
        /// Tìm kiếm và lấy danh sách đơn hàng dưới dạng phân trang
        /// </summary>
        public static async Task<PagedResult<OrderSearchInfo>> ListOrdersAsync(OrderSearchInput input)
        {
            return await orderDB.ListAsync(input);
        }

        /// <summary>
        /// Lấy thông tin chi tiết của một đơn hàng
        /// </summary>
        public static async Task<OrderSearchInfo?> GetOrderAsync(int orderID)
        {
            return await orderDB.GetAsync(orderID);
        }
        public static async Task<List<OrderStatusEnum>> ListOrderStatusesAsync()
        {
            return await orderDB.ListStatusesAsync();
        }

        /// <summary>
        /// 1.Tạo đơn hàng mới
        /// </summary>
        public static async Task<int> AddOrderAsync(int customerID, string deliveryProvince, string deliveryAddress)
        {
            var order = new Order()
            {
                CustomerID = customerID == 0 ? null : customerID,
                DeliveryProvince = deliveryProvince,
                DeliveryAddress = deliveryAddress,
                Status = OrderStatusEnum.New,
                OrderTime = DateTime.Now
            };
            return await orderDB.AddAsync(order);
        }

        /// <summary>
        /// Xóa đơn hàng
        /// </summary>
        public static async Task<bool> DeleteOrderAsync(int orderID)
        {
            if (orderID <= 0)
                return false;

            var order = await orderDB.GetAsync(orderID);
            if (order == null)
                return false;

            // Chỉ cho phép xóa khi đơn hàng còn mới & vừa mới duyệt 
            if(order.Status != OrderStatusEnum.New &&
                order.Status != OrderStatusEnum.Accepted)
                return false;

            return await orderDB.DeleteAsync(orderID);
        }
        #endregion

        #region Order Status Processing

        /// <summary>
        /// Duyệt đơn hàng
        /// </summary>
        public static async Task<bool> AcceptOrderAsync(int orderID, int employeeID)
        {
            var order = await orderDB.GetAsync(orderID);
            if (order == null)
                return false;

            if (order.Status != OrderStatusEnum.New)
                return false;

            var details = await orderDB.ListDetailsAsync(orderID);
            if (details == null || !details.Any())
                return false;

            order.EmployeeID = employeeID;
            order.AcceptTime = DateTime.Now;
            order.Status = OrderStatusEnum.Accepted;

            return await orderDB.UpdateAsync(order);
        }

        /// <summary>
        /// Từ chối đơn hàng
        /// </summary>
        public static async Task<bool> RejectOrderAsync(int orderID, int employeeID)
        {
            var order = await orderDB.GetAsync(orderID);
            if (order == null)
                return false;

            if (order.Status != OrderStatusEnum.New)
                return false;

            order.EmployeeID = employeeID;
            order.FinishedTime = DateTime.Now;
            order.Status = OrderStatusEnum.Rejected;

            return await orderDB.UpdateAsync(order);
        }

        /// <summary>
        /// Hủy đơn hàng
        /// </summary>
        public static async Task<bool> CancelOrderAsync(int orderID, int employeeID)
        {
            var order = await orderDB.GetAsync(orderID);
            if (order == null)
                return false;

            if (order.Status != OrderStatusEnum.New &&
                order.Status != OrderStatusEnum.Accepted &&
                order.Status != OrderStatusEnum.Shipping)
                return false;

            order.EmployeeID = employeeID;
            order.FinishedTime = DateTime.Now;
            order.Status = OrderStatusEnum.Cancelled;

            return await orderDB.UpdateAsync(order);
        }

        /// <summary>
        /// Giao đơn hàng cho người giao hàng
        /// </summary>
        public static async Task<bool> ShipOrderAsync(int orderID, int shipperID)
        {
            var order = await orderDB.GetAsync(orderID);
            if (order == null)
                return false;

            if (order.Status != OrderStatusEnum.Accepted)
                return false;

            order.ShipperID = shipperID;
            order.ShippedTime = DateTime.Now;
            order.Status = OrderStatusEnum.Shipping;

            return await orderDB.UpdateAsync(order);
        }

        /// <summary>
        /// Hoàn tất đơn hàng
        /// </summary>
        public static async Task<bool> CompleteOrderAsync(int orderID)
        {
            var order = await orderDB.GetAsync(orderID);
            if (order == null)
                return false;

            if (order.Status != OrderStatusEnum.Shipping &&
                order.Status != OrderStatusEnum.Accepted)
                return false;

            order.FinishedTime = DateTime.Now;
            order.Status = OrderStatusEnum.Completed;

            return await orderDB.UpdateAsync(order);
        }

        public static async Task<int> CheckoutAsync(
          int customerID,
          string deliveryProvince,
          string deliveryAddress,
          List<CartItem> cart,
          List<Province> provinces)
            {
                deliveryProvince = deliveryProvince?.Trim() ?? "";
                deliveryAddress = deliveryAddress?.Trim() ?? "";

                if (customerID <= 0)
                    return 0;

                if (cart == null || !cart.Any())
                    return 0;

                if (string.IsNullOrWhiteSpace(deliveryProvince))
                    return 0;

                if (string.IsNullOrWhiteSpace(deliveryAddress))
                    return 0;

                bool provinceExists = provinces.Any(p => p.ProvinceName == deliveryProvince);
                if (!provinceExists)
                    return 0;

                int orderId = await AddOrderAsync(customerID, deliveryProvince, deliveryAddress);
                if (orderId <= 0)
                    return 0;

                foreach (var item in cart)
                {
                    bool result = await AddDetailAsync(orderId, item.ProductID, item.Quantity, item.SalePrice);
                    if (!result)
                    {
                        await DeleteOrderAsync(orderId);
                        return 0;
                    }
                }

                return orderId;
            }
        #endregion

        #region Order Detail

        /// <summary>
        /// Lấy danh sách mặt hàng của đơn hàng
        /// </summary>
        public static async Task<List<OrderDetailViewInfo>> ListDetailsAsync(int orderID)
        {
            return await orderDB.ListDetailsAsync(orderID);
        }

        /// <summary>
        /// Lấy thông tin một mặt hàng trong đơn hàng
        /// </summary>
        public static async Task<OrderDetailViewInfo?> GetDetailAsync(int orderID, int productID)
        {
            return await orderDB.GetDetailAsync(orderID, productID);
        }
       
        /// <summary>
        /// Thêm mặt hàng vào đơn hàng
        /// </summary>
        public static async Task<bool> AddDetailAsync(int orderID, int productID, int quantity, decimal salePrice)
        {
            // Kiểm tra dữ liệu đầu vào
            if (orderID <= 0)
                return false;

            if (productID <= 0)
                return false;

            if (quantity <= 0)
                return false;

            if (salePrice <= 0)
                return false;

            // Kiểm tra đơn hàng tồn tại
            var order = await orderDB.GetAsync(orderID);
            if (order == null)
                return false;

            // Chỉ cho phép thêm hàng khi đơn còn ở trạng thái mới lập
            if (order.Status != OrderStatusEnum.New)
                return false;

            // Kiểm tra mặt hàng đã có trong đơn chưa
            var detail = await orderDB.GetDetailAsync(orderID, productID);
            if (detail != null)
                return false;

            // Tạo dữ liệu chi tiết đơn hàng trong business layer
            var data = new OrderDetail()
            {
                OrderID = orderID,
                ProductID = productID,
                Quantity = quantity,
                SalePrice = salePrice
            };

            return await orderDB.AddDetailAsync(data);
        }
       
        /// <summary>
        /// Cập nhật mặt hàng trong đơn hàng
        /// </summary>
        public static async Task<bool> UpdateDetailAsync(OrderDetail data)
        {
            if (data == null)
                return false;

            if (data.OrderID <= 0 || data.ProductID <= 0)
                return false;

            if (data.Quantity <= 0)
                return false;

            if (data.SalePrice <= 0)
                return false;

            var order = await orderDB.GetAsync(data.OrderID);
            if (order == null)
                return false;

            // Chỉ cho phép sửa khi đơn còn mới
            if (order.Status != OrderStatusEnum.New)
                return false;

            var oldDetail = await orderDB.GetDetailAsync(data.OrderID, data.ProductID);
            if (oldDetail == null)
                return false;

            return await orderDB.UpdateDetailAsync(data);
        }

        /// <summary>
        /// Xóa mặt hàng khỏi đơn hàng
        /// </summary>
        public static async Task<bool> DeleteDetailAsync(int orderID, int productID)
        {
            if (orderID <= 0 || productID <= 0)
                return false;

            var order = await orderDB.GetAsync(orderID);
            if (order == null)
                return false;

            // Chỉ cho phép xóa khi đơn còn mới
            if (order.Status != OrderStatusEnum.New)
                return false;

            var oldDetail = await orderDB.GetDetailAsync(orderID, productID);
            if (oldDetail == null)
                return false;

            return await orderDB.DeleteDetailAsync(orderID, productID);
        }

        #endregion
    }
}