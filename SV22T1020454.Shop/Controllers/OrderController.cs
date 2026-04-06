using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using SV22T1020454.BusinessLayers;
using SV22T1020454.Models.Common;
using SV22T1020454.Models.Sales;
using SV22T1020454.Shop.AppCodes;

namespace SV22T1020454.Shop.Controllers
{
    [Authorize]
    public class OrderController : Controller
    {
        private const string SHOPPING_CART = "SHOPPING_CART";
        private readonly IConfiguration _configuration;

        public OrderController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        private int OrderPageSize
        {
            get
            {
                return int.TryParse(_configuration["OrderPageSize"], out int pageSize) ? pageSize : 10;
            }
        }

        private List<CartItem> GetShoppingCart()
        {
            var cart = HttpContext.Session.GetObject<List<CartItem>>(SHOPPING_CART);
            return cart ?? new List<CartItem>();
        }

        private void ClearShoppingCart()
        {
            HttpContext.Session.Remove(SHOPPING_CART);
        }

        private int GetCurrentCustomerId()
        {
            int customerId = 0;
            int.TryParse(User.FindFirst("UserId")?.Value, out customerId);
            return customerId;
        }

        [HttpGet]
        public async Task<IActionResult> Checkout()
        {
            ViewData["Title"] = "Đặt hàng";

            var cart = GetShoppingCart();
            if (!cart.Any())
                return RedirectToAction("Index", "Cart");

            int customerId = GetCurrentCustomerId();
            if (customerId <= 0)
                return RedirectToAction("Login", "Account");

            var customer = await PartnerDataService.GetCustomerAsync(customerId);
            if (customer == null)
                return RedirectToAction("Login", "Account");

            ViewBag.Customer = customer;
            ViewBag.Provinces = await DictionaryDataService.ListProvincesAsync();

            return View(cart);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Checkout(string deliveryProvince, string deliveryAddress)
        {
            ViewData["Title"] = "Đặt hàng";

            var cart = GetShoppingCart();
            if (!cart.Any())
                return RedirectToAction("Index", "Cart");

            int customerId = GetCurrentCustomerId();
            if (customerId <= 0)
                return RedirectToAction("Login", "Account");

            var customer = await PartnerDataService.GetCustomerAsync(customerId);
            if (customer == null)
                return RedirectToAction("Login", "Account");

            var provinces = await DictionaryDataService.ListProvincesAsync();
            ViewBag.Customer = customer;
            ViewBag.Provinces = provinces;

            int orderId = await SalesDataService.CheckoutAsync(
                customerId,
                deliveryProvince,
                deliveryAddress,
                cart,
                provinces
            );

            if (orderId <= 0)
            {
                ViewBag.Error = "Không thể đặt hàng. Vui lòng kiểm tra lại thông tin giao hàng.";
                return View(cart);
            }

            ClearShoppingCart();
            return RedirectToAction("Success", new { id = orderId });
        }

        [HttpGet]
        public async Task<IActionResult> Success(int id = 0)
        {
            ViewData["Title"] = "Đặt hàng thành công";

            if (id <= 0)
                return RedirectToAction("Index", "Home");

            int customerId = GetCurrentCustomerId();
            if (customerId <= 0)
                return RedirectToAction("Login", "Account");

            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null || order.CustomerID != customerId)
                return RedirectToAction("Index", "Home");

            ViewBag.OrderID = id;
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> Index(int page = 1)
        {
            ViewData["Title"] = "Đơn hàng của tôi";

            int customerId = GetCurrentCustomerId();
            if (customerId <= 0)
                return RedirectToAction("Login", "Account");

            var input = new OrderSearchInput()
            {
                Page = 1,
                PageSize = 1000,
                SearchValue = "",
                CustomerID = customerId,
                Status = 0,
                DateFrom = null,
                DateTo = null
            };

            var data = await SalesDataService.ListOrdersAsync(input);

            var processingOrders = data.DataItems
                .Where(x => x.Status == OrderStatusEnum.New
                         || x.Status == OrderStatusEnum.Accepted
                         || x.Status == OrderStatusEnum.Shipping)
                .OrderByDescending(x => x.OrderTime)
                .ToList();

            int pageSize = OrderPageSize;
            int rowCount = processingOrders.Count;

            var pageData = processingOrders
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            var result = new PagedResult<OrderSearchInfo>()
            {
                Page = page,
                PageSize = pageSize,
                RowCount = rowCount,
                DataItems = pageData
            };

            return View(result);
        }

        [HttpGet]
        public async Task<IActionResult> Detail(int id = 0)
        {
            ViewData["Title"] = "Chi tiết đơn hàng";

            if (id <= 0)
                return RedirectToAction("Index");

            int customerId = GetCurrentCustomerId();
            if (customerId <= 0)
                return RedirectToAction("Login", "Account");

            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null || order.CustomerID != customerId)
                return RedirectToAction("Index");

            var details = await SalesDataService.ListDetailsAsync(id);

            ViewBag.Order = order;
            return View(details);
        }

        [HttpGet]
        public async Task<IActionResult> History(int page = 1)
        {
            ViewData["Title"] = "Lịch sử mua hàng";

            int customerId = GetCurrentCustomerId();
            if (customerId <= 0)
                return RedirectToAction("Login", "Account");

            var input = new OrderSearchInput()
            {
                Page = 1,
                PageSize = 1000,
                SearchValue = "",
                CustomerID = customerId,
                Status = 0,
                DateFrom = null,
                DateTo = null
            };

            var data = await SalesDataService.ListOrdersAsync(input);

            var historyOrders = data.DataItems
                .Where(x => x.Status == OrderStatusEnum.Completed
                         || x.Status == OrderStatusEnum.Cancelled
                         || x.Status == OrderStatusEnum.Rejected)
                .OrderByDescending(x => x.OrderTime)
                .ToList();

            int pageSize = OrderPageSize;
            int rowCount = historyOrders.Count;

            var pageData = historyOrders
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            var result = new PagedResult<OrderSearchInfo>()
            {
                Page = page,
                PageSize = pageSize,
                RowCount = rowCount,
                DataItems = pageData
            };

            return View(result);
        }
    }
}