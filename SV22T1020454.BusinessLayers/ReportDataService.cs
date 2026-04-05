using SV22T1020454.Models.Common;
using SV22T1020454.Models.Sales;

namespace SV22T1020454.BusinessLayers
{
    public static class ReportDataService
    {
        public static async Task<DashboardData> GetDashboardDataAsync()
        {
            var today = DateTime.Today;

            var ordersTodayInput = new OrderSearchInput()
            {
                Page = 1,
                PageSize = 1000,
                SearchValue = "",
                Status = 0,
                DateFrom = today,
                DateTo = today
            };

            var allOrdersInput = new OrderSearchInput()
            {
                Page = 1,
                PageSize = 1000,
                SearchValue = "",
                Status = 0,
                DateFrom = null,
                DateTo = null
            };

            var ordersToday = await SalesDataService.ListOrdersAsync(ordersTodayInput);
            var allOrders = await SalesDataService.ListOrdersAsync(allOrdersInput);

            var customers = await PartnerDataService.ListCustomersAsync(new PaginationSearchInput()
            {
                Page = 1,
                PageSize = 1000,
                SearchValue = ""
            });

            var products = await CatalogDataService.ListProductsAsync(new Models.Catalog.ProductSearchInput()
            {
                Page = 1,
                PageSize = 1000,
                SearchValue = "",
                CategoryID = 0,
                SupplierID = 0,
                MinPrice = 0,
                MaxPrice = 0
            });

            var completedOrdersToday = ordersToday.DataItems
                .Where(x => x.Status == OrderStatusEnum.Completed)
                .ToList();

            var result = new DashboardData()
            {
                TodayRevenue = completedOrdersToday.Sum(x => x.SumOfPrice),
                TodayOrderCount = ordersToday.RowCount,
                CustomerCount = customers.RowCount,
                ProductCount = products.RowCount
            };

            // Đơn hàng cần xử lý
            foreach (var order in allOrders.DataItems
                         .Where(x => x.Status == OrderStatusEnum.New || x.Status == OrderStatusEnum.Accepted)
                         .OrderByDescending(x => x.OrderTime)
                         .Take(5))
            {
                result.PendingOrders.Add(new PendingOrderItem()
                {
                    OrderID = order.OrderID,
                    CustomerName = order.CustomerName ?? "",
                    OrderTime = order.OrderTime,
                    TotalAmount = order.SumOfPrice,
                    StatusText = order.Status == OrderStatusEnum.New ? "Đang chờ duyệt" : "Chờ giao hàng",
                    StatusClass = order.Status == OrderStatusEnum.New ? "bg-danger" : "bg-warning"
                });
            }

            // Doanh thu 6 tháng gần nhất
            for (int i = 5; i >= 0; i--)
            {
                var month = DateTime.Today.AddMonths(-i);

                var monthInput = new OrderSearchInput()
                {
                    Page = 1,
                    PageSize = 1000,
                    SearchValue = "",
                    Status = 0,
                    DateFrom = new DateTime(month.Year, month.Month, 1),
                    DateTo = new DateTime(month.Year, month.Month, DateTime.DaysInMonth(month.Year, month.Month))
                };

                var monthOrders = await SalesDataService.ListOrdersAsync(monthInput);

                result.MonthlyRevenues.Add(new MonthlyRevenueItem()
                {
                    Month = $"Tháng {month.Month}",
                    Revenue = monthOrders.DataItems
                        .Where(x => x.Status == OrderStatusEnum.Completed)
                        .Sum(x => x.SumOfPrice)
                });
            }

            // Top sản phẩm bán chạy
            var productSales = new Dictionary<int, TopSellingProductItem>();

            foreach (var order in allOrders.DataItems
                         .Where(x => x.Status == OrderStatusEnum.Completed))
            {
                var details = await SalesDataService.ListDetailsAsync(order.OrderID);

                foreach (var detail in details)
                {
                    if (productSales.ContainsKey(detail.ProductID))
                    {
                        productSales[detail.ProductID].Quantity += detail.Quantity;
                    }
                    else
                    {
                        productSales.Add(detail.ProductID, new TopSellingProductItem()
                        {
                            ProductName = detail.ProductName,
                            Quantity = detail.Quantity
                        });
                    }
                }
            }

            result.TopSellingProducts = productSales.Values
                                                   .OrderByDescending(x => x.Quantity)
                                                   .Take(5)
                                                   .ToList();

            return result;
        }
    }
}