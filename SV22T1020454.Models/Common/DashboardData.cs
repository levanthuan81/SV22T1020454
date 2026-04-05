namespace SV22T1020454.Models.Common
{
    public class DashboardData
    {
        public decimal TodayRevenue { get; set; }
        public int TodayOrderCount { get; set; }
        public int CustomerCount { get; set; }
        public int ProductCount { get; set; }

        public List<MonthlyRevenueItem> MonthlyRevenues { get; set; } = new();
        public List<TopSellingProductItem> TopSellingProducts { get; set; } = new();
        public List<PendingOrderItem> PendingOrders { get; set; } = new();
    }

    public class MonthlyRevenueItem
    {
        public string Month { get; set; } = "";
        public decimal Revenue { get; set; }
    }

    public class TopSellingProductItem
    {
        public string ProductName { get; set; } = "";
        public int Quantity { get; set; }
    }

    public class PendingOrderItem
    {
        public int OrderID { get; set; }
        public string CustomerName { get; set; } = "";
        public DateTime OrderTime { get; set; }
        public decimal TotalAmount { get; set; }
        public string StatusText { get; set; } = "";
        public string StatusClass { get; set; } = "bg-secondary";
    }
}