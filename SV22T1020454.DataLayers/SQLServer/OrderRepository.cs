using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020454.DataLayers.Interfaces;
using SV22T1020454.Models.Common;
using SV22T1020454.Models.Partner;
using SV22T1020454.Models.Sales;

namespace SV22T1020454.DataLayers.SQLServer
{
    public class OrderRepository : IOrderRepository
    {
        private readonly string _connectionString;

        public OrderRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        // ==================== ORDER ====================
        public async Task<PagedResult<OrderSearchInfo>> ListAsync(OrderSearchInput input)
        {
            using var connection = new SqlConnection(_connectionString);

            string searchValue = input.SearchValue ?? "";

            string where = @"WHERE (@searchValue = N''
                               OR c.CustomerName LIKE N'%' + @searchValue + '%'
                               OR o.DeliveryAddress LIKE N'%' + @searchValue + '%')
                             AND (@status = 0 OR o.Status = @status)
                             AND (@dateFrom IS NULL OR CAST(o.OrderTime AS date) >= @dateFrom)
                             AND (@dateTo IS NULL OR CAST(o.OrderTime AS date) <= @dateTo)
                            AND (@customerID = 0 OR o.CustomerID = @customerID)";

            string countSql = $@"SELECT COUNT(*)
                                 FROM Orders o
                                      LEFT JOIN Customers c ON o.CustomerID = c.CustomerID
                                 {where}";

            int rowCount = await connection.ExecuteScalarAsync<int>(countSql, new
            {
                searchValue,
                status = (int)input.Status,
                dateFrom = input.DateFrom?.Date,
                dateTo = input.DateTo?.Date,
                customerID = input.CustomerID
            });

            string listSql = $@"SELECT o.*,
                                       ISNULL(c.CustomerName, '') AS CustomerName,
                                       ISNULL(c.Phone, '') AS CustomerPhone,
                                       ISNULL(e.FullName, '') AS EmployeeName,
                                       ISNULL(SUM(od.Quantity * od.SalePrice), 0) AS SumOfPrice
                                FROM Orders o
                                     LEFT JOIN Customers c ON o.CustomerID = c.CustomerID
                                     LEFT JOIN Employees e ON o.EmployeeID = e.EmployeeID
                                     LEFT JOIN OrderDetails od ON o.OrderID = od.OrderID
                                {where}
                                GROUP BY o.OrderID, o.CustomerID, o.OrderTime, o.DeliveryProvince, o.DeliveryAddress,
                                         o.EmployeeID, o.AcceptTime, o.ShipperID, o.ShippedTime, o.FinishedTime, o.Status,
                                         c.CustomerName, c.Phone, e.FullName
                                ORDER BY o.OrderTime DESC";

            if (input.PageSize > 0)
            {
                listSql += " OFFSET (@page - 1) * @pageSize ROWS FETCH NEXT @pageSize ROWS ONLY";
            }

            var data = await connection.QueryAsync<OrderSearchInfo>(listSql, new
            {
                page = input.Page,
                pageSize = input.PageSize,
                searchValue,
                status = (int)input.Status,
                dateFrom = input.DateFrom?.Date,
                dateTo = input.DateTo?.Date,
                customerID = input.CustomerID
            });

            return new PagedResult<OrderSearchInfo>
            {
                Page = input.Page,
                PageSize = input.PageSize,
                RowCount = rowCount,
                DataItems = data.ToList()
            };
        }

        public async Task<OrderSearchInfo?> GetAsync(int orderID)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"SELECT o.*,
                                  ISNULL(e.FullName, '') AS EmployeeName,
                                  ISNULL(c.CustomerName, '') AS CustomerName,
                                  ISNULL(c.ContactName, '') AS CustomerContactName,
                                  ISNULL(c.Email, '') AS CustomerEmail,
                                  ISNULL(c.Phone, '') AS CustomerPhone,
                                  ISNULL(c.Address, '') AS CustomerAddress,
                                  ISNULL(s.ShipperName, '') AS ShipperName,
                                  ISNULL(s.Phone, '') AS ShipperPhone
                           FROM Orders o
                                LEFT JOIN Employees e ON o.EmployeeID = e.EmployeeID
                                LEFT JOIN Customers c ON o.CustomerID = c.CustomerID
                                LEFT JOIN Shippers s ON o.ShipperID = s.ShipperID
                           WHERE o.OrderID = @OrderID";

            return await connection.QueryFirstOrDefaultAsync<OrderSearchInfo>(sql, new
            {
                OrderID = orderID
            });
        }

        public async Task<int> AddAsync(Order data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"INSERT INTO Orders
                           (
                               CustomerID,
                               OrderTime,
                               DeliveryProvince,
                               DeliveryAddress,
                               EmployeeID,
                               AcceptTime,
                               ShipperID,
                               ShippedTime,
                               FinishedTime,
                               Status
                           )
                           VALUES
                           (
                               @CustomerID,
                               @OrderTime,
                               @DeliveryProvince,
                               @DeliveryAddress,
                               @EmployeeID,
                               @AcceptTime,
                               @ShipperID,
                               @ShippedTime,
                               @FinishedTime,
                               @Status
                           );
                           SELECT CAST(SCOPE_IDENTITY() AS INT);";

            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        public async Task<bool> UpdateAsync(Order data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"UPDATE Orders
                           SET CustomerID = @CustomerID,
                               OrderTime = @OrderTime,
                               DeliveryProvince = @DeliveryProvince,
                               DeliveryAddress = @DeliveryAddress,
                               EmployeeID = @EmployeeID,
                               AcceptTime = @AcceptTime,
                               ShipperID = @ShipperID,
                               ShippedTime = @ShippedTime,
                               FinishedTime = @FinishedTime,
                               Status = @Status
                           WHERE OrderID = @OrderID";

            return await connection.ExecuteAsync(sql, data) > 0;
        }

        public async Task<bool> DeleteAsync(int orderID)
        {
            using var connection = new SqlConnection(_connectionString);

            // Xóa chi tiết trước
            string deleteDetailSql = @"DELETE FROM OrderDetails WHERE OrderID = @OrderID";
            await connection.ExecuteAsync(deleteDetailSql, new { OrderID = orderID });

            // Xóa đơn hàng
            string deleteOrderSql = @"DELETE FROM Orders WHERE OrderID = @OrderID";
            return await connection.ExecuteAsync(deleteOrderSql, new { OrderID = orderID }) > 0;
        }

        // ==================== ORDER DETAIL ====================
        public async Task<List<OrderDetailViewInfo>> ListDetailsAsync(int orderID)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"SELECT od.*,
                                  p.ProductName,
                                  p.Unit,
                                  ISNULL(p.Photo, '') AS Photo
                           FROM OrderDetails od
                                INNER JOIN Products p ON od.ProductID = p.ProductID
                           WHERE od.OrderID = @OrderID
                           ORDER BY p.ProductName";

            var data = await connection.QueryAsync<OrderDetailViewInfo>(sql, new
            {
                OrderID = orderID
            });

            return data.ToList();
        }

        public async Task<OrderDetailViewInfo?> GetDetailAsync(int orderID, int productID)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"SELECT od.*,
                                  p.ProductName,
                                  p.Unit,
                                  ISNULL(p.Photo, '') AS Photo
                           FROM OrderDetails od
                                INNER JOIN Products p ON od.ProductID = p.ProductID
                           WHERE od.OrderID = @OrderID
                             AND od.ProductID = @ProductID";

            return await connection.QueryFirstOrDefaultAsync<OrderDetailViewInfo>(sql, new
            {
                OrderID = orderID,
                ProductID = productID
            });
        }

        public async Task<bool> AddDetailAsync(OrderDetail data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"INSERT INTO OrderDetails
                           (
                               OrderID,
                               ProductID,
                               Quantity,
                               SalePrice
                           )
                           VALUES
                           (
                               @OrderID,
                               @ProductID,
                               @Quantity,
                               @SalePrice
                           )";

            return await connection.ExecuteAsync(sql, data) > 0;
        }

        public async Task<bool> UpdateDetailAsync(OrderDetail data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"UPDATE OrderDetails
                           SET Quantity = @Quantity,
                               SalePrice = @SalePrice
                           WHERE OrderID = @OrderID
                             AND ProductID = @ProductID";

            return await connection.ExecuteAsync(sql, data) > 0;
        }

        public async Task<bool> DeleteDetailAsync(int orderID, int productID)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"DELETE FROM OrderDetails
                           WHERE OrderID = @OrderID
                             AND ProductID = @ProductID";

            return await connection.ExecuteAsync(sql, new
            {
                OrderID = orderID,
                ProductID = productID
            }) > 0;
        }

        // ==================== ORDER STATUS ====================
        public async Task<List<OrderStatusEnum>> ListStatusesAsync()
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"SELECT Status
                           FROM OrderStatus
                           ORDER BY Status";

            var data = await connection.QueryAsync<int>(sql);
            return data.Select(s => (OrderStatusEnum)s).ToList();
        }

        public async Task<string?> GetStatusDescriptionAsync(OrderStatusEnum status)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"SELECT Description
                           FROM OrderStatus
                           WHERE Status = @Status";

            return await connection.QueryFirstOrDefaultAsync<string>(sql, new
            {
                Status = (int)status
            });
        }
    }
}