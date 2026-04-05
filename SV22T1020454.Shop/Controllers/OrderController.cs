using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020454.BusinessLayers;
using SV22T1020454.Models.Sales;
using SV22T1020454.Shop.AppCodes;

namespace SV22T1020454.Shop.Controllers
{
    [Authorize]
    public class OrderController : Controller
    {
        private const string SHOPPING_CART = "SHOPPING_CART";

        private List<CartItem> GetShoppingCart()
        {
            var cart = HttpContext.Session.GetObject<List<CartItem>>(SHOPPING_CART);
            if (cart == null)
                cart = new List<CartItem>();

            return cart;
        }

        private void SaveShoppingCart(List<CartItem> cart)
        {
            HttpContext.Session.SetObject(SHOPPING_CART, cart);
        }

        private void ClearShoppingCart()
        {
            HttpContext.Session.Remove(SHOPPING_CART);
        }

        [HttpGet]
        public async Task<IActionResult> Checkout()
        {
            ViewData["Title"] = "Đặt hàng";

            var cart = GetShoppingCart();
            if (!cart.Any())
                return RedirectToAction("Index", "Cart");

            int customerId = 0;
            int.TryParse(User.FindFirst("UserId")?.Value, out customerId);
            if (customerId <= 0)
                return RedirectToAction("Login", "Account");

            var customer = await PartnerDataService.GetCustomerAsync(customerId);
            if (customer == null)
                return RedirectToAction("Login", "Account");

            var provinces = await DictionaryDataService.ListProvincesAsync();
            ViewBag.Customer = customer;
            ViewBag.Provinces = provinces;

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

            int customerId = 0;
            int.TryParse(User.FindFirst("UserId")?.Value, out customerId);
            if (customerId <= 0)
                return RedirectToAction("Login", "Account");

            var customer = await PartnerDataService.GetCustomerAsync(customerId);
            if (customer == null)
                return RedirectToAction("Login", "Account");

            var provinces = await DictionaryDataService.ListProvincesAsync();
            ViewBag.Customer = customer;
            ViewBag.Provinces = provinces;

            deliveryProvince = string.IsNullOrWhiteSpace(deliveryProvince) ? "" : deliveryProvince.Trim();
            deliveryAddress = string.IsNullOrWhiteSpace(deliveryAddress) ? "" : deliveryAddress.Trim();

            if (string.IsNullOrWhiteSpace(deliveryProvince) || string.IsNullOrWhiteSpace(deliveryAddress))
            {
                ViewBag.Error = "Vui lòng nhập đầy đủ thông tin giao hàng";
                return View(cart);
            }

            bool provinceExists = provinces.Any(p => p.ProvinceName == deliveryProvince);
            if (!provinceExists)
            {
                ViewBag.Error = "Tỉnh/Thành không hợp lệ";
                return View(cart);
            }

            int orderId = await SalesDataService.AddOrderAsync(customerId, deliveryProvince, deliveryAddress);
            if (orderId <= 0)
            {
                ViewBag.Error = "Không thể tạo đơn hàng";
                return View(cart);
            }

            foreach (var item in cart)
            {
                bool result = await SalesDataService.AddDetailAsync(
                    orderId,
                    item.ProductID,
                    item.Quantity,
                    item.SalePrice
                );

                if (!result)
                {
                    ViewBag.Error = "Không thể lưu chi tiết đơn hàng";
                    return View(cart);
                }
            }

            ClearShoppingCart();
            return RedirectToAction("Success", new { id = orderId });
        }

        [HttpGet]
        public IActionResult Success(int id = 0)
        {
            ViewData["Title"] = "Đặt hàng thành công";
            ViewBag.OrderID = id;
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> Index(int page = 1)
        {
            ViewData["Title"] = "Đơn hàng của tôi";

            int customerId = 0;
            int.TryParse(User.FindFirst("UserId")?.Value, out customerId);
            if (customerId <= 0)
                return RedirectToAction("Login", "Account");

            var input = new OrderSearchInput()
            {
                Page = page,
                PageSize = 10,
                SearchValue = "",
                CustomerID = customerId,
                Status = 0,
                DateFrom = null,
                DateTo = null
            };

            var data = await SalesDataService.ListOrdersAsync(input);
            return View(data);
        }

        [HttpGet]
        public async Task<IActionResult> Detail(int id = 0)
        {
            ViewData["Title"] = "Chi tiết đơn hàng";

            if (id <= 0)
                return RedirectToAction("Index");

            int customerId = 0;
            int.TryParse(User.FindFirst("UserId")?.Value, out customerId);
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

            int customerId = 0;
            int.TryParse(User.FindFirst("UserId")?.Value, out customerId);
            if (customerId <= 0)
                return RedirectToAction("Login", "Account");

            var input = new OrderSearchInput()
            {
                Page = page,
                PageSize = 10,
                SearchValue = "",
                CustomerID = customerId,
                Status = 0,
                DateFrom = null,
                DateTo = null
            };

            var data = await SalesDataService.ListOrdersAsync(input);
            return View(data);
        }
    }
}