using Microsoft.AspNetCore.Mvc;
using SV22T1020454.BusinessLayers;
using SV22T1020454.Models.Sales;
using SV22T1020454.Shop.AppCodes;

namespace SV22T1020454.Shop.Controllers
{
    public class CartController : Controller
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

        public IActionResult Index()
        {
            ViewData["Title"] = "Giỏ hàng";
            var cart = GetShoppingCart();
            return View(cart);
        }

        [HttpPost]
        public async Task<IActionResult> Add(int id = 0, int quantity = 1)
        {
            if (id <= 0)
                return Json(new
                {
                    success = false,
                    message = "Dữ liệu sản phẩm không hợp lệ"
                });

            var product = await CatalogDataService.GetProductAsync(id);
            if (product == null)
                return Json(new
                {
                    success = false,
                    message = "Sản phẩm không tồn tại"
                });

            if (!product.IsSelling)
                return Json(new
                {
                    success = false,
                    message = "Sản phẩm đã ngừng kinh doanh"
                });

            quantity = quantity <= 0 ? 1 : quantity;

            var cart = GetShoppingCart();
            var item = cart.FirstOrDefault(m => m.ProductID == id);

            if (item == null)
            {
                cart.Add(new CartItem()
                {
                    ProductID = product.ProductID,
                    ProductName = product.ProductName,
                    Unit = product.Unit,
                    SalePrice = product.Price,
                    Quantity = quantity,
                    Photo = product.Photo ?? ""
                });
            }
            else
            {
                item.Quantity += quantity;
            }

            SaveShoppingCart(cart);

            int cartCount = cart.Sum(x => x.Quantity);

            return Json(new
            {
                success = true,
                cartCount = cartCount,
                message = "Đã thêm sản phẩm vào giỏ hàng"
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Update(int productID = 0, int quantity = 0)
        {
            var cart = GetShoppingCart();
            var item = cart.FirstOrDefault(m => m.ProductID == productID);

            if (item == null)
            {
                return Json(new
                {
                    success = false,
                    message = "Sản phẩm không tồn tại trong giỏ hàng"
                });
            }

            if (quantity <= 0)
            {
                cart.Remove(item);
                SaveShoppingCart(cart);

                return Json(new
                {
                    success = true,
                    removed = true,
                    cartCount = cart.Sum(x => x.Quantity),
                    message = "Đã xóa sản phẩm khỏi giỏ hàng"
                });
            }

            item.Quantity = quantity;
            SaveShoppingCart(cart);

            return Json(new
            {
                success = true,
                removed = false,
                cartCount = cart.Sum(x => x.Quantity),
                itemTotal = item.TotalPrice,
                totalAmount = cart.Sum(x => x.TotalPrice),
                totalQuantity = cart.Sum(x => x.Quantity),
                productID = item.ProductID,
                message = "Cập nhật giỏ hàng thành công"
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Remove(int id = 0)
        {
            var cart = GetShoppingCart();
            var item = cart.FirstOrDefault(m => m.ProductID == id);

            if (item != null)
                cart.Remove(item);

            SaveShoppingCart(cart);
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Clear()
        {
            HttpContext.Session.Remove(SHOPPING_CART);
            return RedirectToAction("Index");
        }
    }
}