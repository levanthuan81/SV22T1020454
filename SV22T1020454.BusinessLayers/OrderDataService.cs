using SV22T1020454.DataLayers.SQLServer;
using SV22T1020454.Models.Common;
using SV22T1020454.Models.Sales;

namespace SV22T1020454.BusinessLayers
{
    /// <summary>
    /// Cung cấp các chức năng xử lý dữ liệu liên quan đến đơn hàng
    /// </summary>
    public static class OrderDataService
    {
        private static readonly OrderRepository orderDB;

        static OrderDataService()
        {
            orderDB = new OrderRepository(Configuration.ConnectionString);
        }

        // ==================== ORDER ====================
        //public static async Task<PagedResult<OrderSearchInfo>> ListOrdersAsync(OrderSearchInput input)
        //{
        //    return await orderDB.ListAsync(input);
        //}

        //public static async Task<OrderSearchInfo?> GetOrderAsync(int orderID)
        //{
        //    return await orderDB.GetAsync(orderID);
        //}

        //public static async Task<int> AddOrderAsync(Order data)
        //{
        //    return await orderDB.AddAsync(data);
        //}

        //public static async Task<bool> UpdateOrderAsync(Order data)
        //{
        //    return await orderDB.UpdateAsync(data);
        //}

        //public static async Task<bool> DeleteOrderAsync(int orderID)
        //{
        //    return await orderDB.DeleteAsync(orderID);
        //}

        // ==================== ORDER DETAIL ====================
        //public static async Task<List<OrderDetailViewInfo>> ListDetailsAsync(int orderID)
        //{
        //    return await orderDB.ListDetailsAsync(orderID);
        //}

        //public static async Task<OrderDetailViewInfo?> GetDetailAsync(int orderID, int productID)
        //{
        //    return await orderDB.GetDetailAsync(orderID, productID);
        //}

        //public static async Task<bool> AddDetailAsync(OrderDetail data)
        //{
        //    return await orderDB.AddDetailAsync(data);
        //}

        //public static async Task<bool> UpdateDetailAsync(OrderDetail data)
        //{
        //    return await orderDB.UpdateDetailAsync(data);
        //}

        //public static async Task<bool> DeleteDetailAsync(int orderID, int productID)
        //{
        //    return await orderDB.DeleteDetailAsync(orderID, productID);
        //}

        // ==================== ORDER STATUS ====================
        //public static async Task<List<OrderStatusEnum>> ListOrderStatusesAsync()
        //{
        //    return await orderDB.ListStatusesAsync();
        //}

        //public static async Task<string?> GetOrderStatusDescriptionAsync(OrderStatusEnum status)
        //{
        //    return await orderDB.GetStatusDescriptionAsync(status);
        //}
    }
}