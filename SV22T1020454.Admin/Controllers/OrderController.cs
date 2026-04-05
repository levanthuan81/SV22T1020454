using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020454.BusinessLayers;
using SV22T1020454.Models.Catalog;
using SV22T1020454.Models.Sales;
using Microsoft.AspNetCore.Mvc.Rendering;
using SV22T1020454.Models.Common;

namespace SV22T1020454.Admin.Controllers
{
    [Authorize(Roles = WebUserRoles.Sales + "," + WebUserRoles.Administrator)]
    /// <summary>
    /// Thực hiện các chức năng quản lý và xử lý đơn hàng
    /// </summary>
    public class OrderController : Controller
    {
        private const string SEARCH_PRODUCT = "SearchProductToSale";

        /// <summary>
        /// Tạm thời lấy mã nhân viên đang đăng nhập.
        /// Bạn thay lại theo cơ chế đăng nhập của hệ thống nếu đã có sẵn.
        /// </summary>
        private int GetCurrentEmployeeID()
        {
            int employeeID = 0;
            int.TryParse(User.FindFirst("UserId")?.Value, out employeeID);
            return employeeID;
        }

        /// <summary>
        /// Nhập điều kiện tìm kiếm và hiển thị giao diện danh sách đơn hàng
        /// </summary>
        public async Task<IActionResult> Index()
        {
            var input = ApplicationContext.GetSessionData<OrderSearchInput>("OrderSearchInput");
            if (input == null)
                input = new OrderSearchInput()
                {
                    Page = 1,
                    PageSize = ApplicationContext.PageSize,
                    SearchValue = "",
                    Status = 0
                };

            ViewBag.Title = "Quản lý đơn hàng";
            ViewBag.OrderStatuses = await SalesDataService.ListOrderStatusesAsync();
            return View(input);
        }

        /// <summary>
        /// Tìm kiếm và hiển thị danh sách đơn hàng
        /// </summary>
        public async Task<IActionResult> Search(OrderSearchInput input)
        {
            if (input.Page < 1)
                input.Page = 1;

            if (input.PageSize <= 0)
                input.PageSize = ApplicationContext.PageSize;

            input.SearchValue ??= "";

            var result = await SalesDataService.ListOrdersAsync(input);
            ApplicationContext.SetSessionData("OrderSearchInput", input);

            return PartialView(result);
        }

        /// <summary>
        /// Hiển thị giao diện lập đơn hàng mới============================.1.
        /// </summary>
        public async Task<IActionResult> Create()
        {
            ViewBag.Title = "Lập đơn hàng";

            var input = ApplicationContext.GetSessionData<ProductSearchInput>(SEARCH_PRODUCT);
            if (input == null)
                input = new ProductSearchInput()
                {
                    Page = 1,
                    PageSize = 3,
                    SearchValue = "",
                    CategoryID = 0,
                    SupplierID = 0,
                    MinPrice = 0,
                    MaxPrice = 0,

                };

            var customers = await PartnerDataService.ListCustomersAsync(new PaginationSearchInput()
            {
                Page = 1,
                PageSize = 1000,
                SearchValue = ""
            });

            ViewBag.Customers = new SelectList(customers.DataItems, "CustomerID", "CustomerName");

            return View(input);
        }
        /// <summary>
        /// Tự động thêm thông tin (địa chỉ +  Tỉnh thành)
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        [HttpGet]
        public async Task<IActionResult> GetCustomer(int id = 0)
        {
            if (id <= 0)
                return Json(new
                {
                    customerID = 0,
                    customerName = "",
                    province = "",
                    address = ""
                });

            var customer = await PartnerDataService.GetCustomerAsync(id);
            if (customer == null)
                return Json(new
                {
                    customerID = 0,
                    customerName = "",
                    province = "",
                    address = ""
                });

            return Json(new
            {
                customerID = customer.CustomerID,
                customerName = customer.CustomerName,
                province = customer.Province ?? "",
                address = customer.Address ?? ""
            });
        }


        [HttpPost]
        public async Task<IActionResult> CreateOrder(int customerID = 0, string province ="", string address="")
        {
            province = province?.Trim() ?? "";
            address = address?.Trim() ?? "";

            // Kiểm tra dữ liệu hợp lệ
            var cart = ShoppingCartHelper.GetShoppingCart();
            if (cart.Count == 0)
                return Json(new ApiResult(0, "Giỏ hàng đang trống"));
            
            // Lập đơn hàng
            int orderID = await SalesDataService.AddOrderAsync(customerID, province, address);
            if (orderID <= 0)
                return Json(new ApiResult(0, "Không thể lập đơn hàng"));

            // Ghi chi tiết đơn hàng
            foreach (var item in cart)
            {
                bool result = await SalesDataService.AddDetailAsync(
                    orderID,
                    item.ProductID,
                    item.Quantity,
                    item.SalePrice
                );

                if (!result)
                    return Json(new ApiResult(0, $"Không thể thêm mặt hàng {item.ProductID} vào đơn hàng"));
            }
            ShoppingCartHelper.ClearCart();
            return Json(new ApiResult(orderID, ""));
        }
     
        /// <summary>
        /// Tìm hàng để bán 
        /// </summary>
        /// <param name="input"></param>
        /// <returns></returns>
        public async Task<IActionResult> SearchProduct(ProductSearchInput input)
        {
            var result = await CatalogDataService.ListProductsAsync(input);
            ApplicationContext.SetSessionData(SEARCH_PRODUCT, input); 
            return PartialView(result);
        }

        public IActionResult ShowCart()
        {
            var cart = ShoppingCartHelper.GetShoppingCart();
            //return View(cart);
            return PartialView(cart);
        }

        /// <summary>
        /// Hiển thị giao diện xử lý đơn hàng
        /// </summary>
        public async Task<IActionResult> Action(int id)
        {
            ViewBag.Title = "Xử lý đơn hàng";

            var data = await SalesDataService.GetOrderAsync(id);
            if (data == null)
                return RedirectToAction("Index");

            return View(data);
        }

        /// <summary>
        /// Hiển thị thông tin chi tiết của một đơn hàng
        /// </summary>
        public async Task<IActionResult> Detail(int id)
        {
            ViewBag.Title = "Chi tiết đơn hàng";

            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null)
                return RedirectToAction("Index");

            ViewBag.OrderDetails = await SalesDataService.ListDetailsAsync(id);
            return View(order);
        }
        /// <summary>
        /// Thêm hàng vào giỏ 
        /// </summary>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> AddCartItem(int productId = 0, int quantity = 0, decimal price = 0)
        {
            //Kiểm tra dữ liệu hợp lệ
            if (productId <= 0)
                return Json(new ApiResult(0, "Mã mặt hàng không hợp lệ"));

            if (quantity <= 0)
                return Json(new ApiResult(0, "Số lượng phải lớn hơn 0"));

            if (price <= 0)
                return Json(new ApiResult(0, "Giá bán không hợp lệ"));

            var product = await CatalogDataService.GetProductAsync(productId);
            if (product == null)
                return Json(new ApiResult(0, "Mặt hàng không tồn tại"));

            if (!product.IsSelling)
                return Json(new ApiResult(0, "Mặt hàng này đã ngưng bán"));
           
            //Thêm hàng vào giỏ 
            var item = new OrderDetailViewInfo()
            {
                ProductID = productId,
                ProductName = product.ProductName,
                Unit = product.Unit,
                Photo = product.Photo ?? "nophoto.png",
                Quantity = quantity,
                SalePrice = price

            };
            ShoppingCartHelper.AddItemToCart(item);
            return Json(new ApiResult(1, ""));      
         }

        // ===== GIỎ HÀNG =====
       
        /// <summary>
        /// Cập nhật thông tin của một mặt hàng trong giỏ hàng 
        /// </summary>
        /// <param name="productId"></param>
        /// <returns></returns>
        [HttpGet]
        public IActionResult EditCartItem(int productId = 0)
        {
            if (productId <= 0)
                return Content("Mã mặt hàng không hợp lệ");

            var item = ShoppingCartHelper.GetCartItem(productId);
            if (item == null)
                return Content("Không tìm thấy mặt hàng trong giỏ hàng");

            return PartialView(item);
        }

        [HttpPost]
        public IActionResult UpdateCartItem(int productID, int quantity, decimal salePrice)
        {
            // Kiểm tra dữ liệu
            if (productID <= 0)
                return Json(new ApiResult(0, "Mã mặt hàng không hợp lệ"));

            if (quantity <= 0)
                return Json(new ApiResult(0, "Số lượng phải lớn hơn 0"));

            if (salePrice <= 0)
                return Json(new ApiResult(0, "Giá bán phải lớn hơn 0"));

            var item = ShoppingCartHelper.GetCartItem(productID);
            if (item == null)
                return Json(new ApiResult(0, "Không tìm thấy mặt hàng trong giỏ hàng"));

            ShoppingCartHelper.UpdateCartItem(productID, quantity, salePrice);
            return Json(new ApiResult(1, ""));
        }

        /// <summary>
        /// Xóa mẳt hàng ra khỏi giỏ hàng 
        /// </summary   
        /// <param name="productId"></param>
        /// <returns></returns>
        public IActionResult DeleteCartItem(int productId = 0)
        {
            if (productId <= 0)
                return Content("Mã mặt hàng không hợp lệ");

            //POST: Xóa hàng khỏi giỏ 
            if (Request.Method == "POST")
            {
                ShoppingCartHelper.RemoveItemFromCart(productId);
                return Json(new ApiResult(1, ""));
            }
            //GET: Hiển thị giao diện để xác nhận 
            ViewBag.ProductID = productId;
            return PartialView();
        }

        /// <summary>
        /// Xóa giỏ hàng 
        /// </summary>
        /// <returns></returns>
        public IActionResult ClearCart()
        {
            // POST: Xóa toàn bộ giỏ hàng
            if (Request.Method == "POST")
            {
                ShoppingCartHelper.ClearCart();
                return Json(new ApiResult(1, ""));
            }

            // GET: Hiển thị giao diện xác nhận
            return PartialView();
        }


        // ===== CHI TIẾT ĐƠN HÀNG =====
        [HttpGet]
        public async Task<IActionResult> EditDetail(int orderID = 0, int productID = 0)
        {
            if (orderID <= 0 || productID <= 0)
                return Content("Tham số không hợp lệ");

            var item = await SalesDataService.GetDetailAsync(orderID, productID);
            if (item == null)
                return Content("Không tìm thấy mặt hàng trong đơn hàng");

            return PartialView(item);
        }

        [HttpPost]
        public async Task<IActionResult> SaveDetail(int orderID, int productID, int quantity, decimal salePrice)
        {
            if (orderID <= 0 || productID <= 0)
                return Json(new ApiResult(0, "Tham số không hợp lệ"));

            if (quantity <= 0)
                return Json(new ApiResult(0, "Số lượng phải lớn hơn 0"));

            if (salePrice <= 0)
                return Json(new ApiResult(0, "Đơn giá phải lớn hơn 0"));

            var data = new OrderDetail()
            {
                OrderID = orderID,
                ProductID = productID,
                Quantity = quantity,
                SalePrice = salePrice
            };

            bool result = await SalesDataService.UpdateDetailAsync(data);
            if (!result)
                return Json(new ApiResult(0, "Không thể cập nhật mặt hàng. Chỉ được sửa khi đơn hàng ở trạng thái New."));

            return Json(new ApiResult(1, ""));
        }

        public async Task<IActionResult> DeleteDetail(int orderID = 0, int productID = 0)
        {
            if (orderID <= 0 || productID <= 0)
                return Content("Tham số không hợp lệ");

            // POST: Xóa mặt hàng khỏi đơn hàng
            if (Request.Method == "POST")
            {
                bool result = await SalesDataService.DeleteDetailAsync(orderID, productID);
                if (!result)
                    return Content("Không thể xóa mặt hàng. Chỉ được xóa khi đơn hàng ở trạng thái New.");

                return RedirectToAction("Detail", new { id = orderID });
            }

            // GET: Hiển thị giao diện xác nhận
            var item = await SalesDataService.GetDetailAsync(orderID, productID);
            if (item == null)
                return Content("Không tìm thấy mặt hàng trong đơn hàng");

            return PartialView(item);
        }
        // ===== XỬ LÝ TRẠNG THÁI ĐƠN HÀNG =====



        [HttpGet]
        public async Task<IActionResult> Accept(int id)
        {
            ViewBag.Title = "Duyệt đơn hàng";

            var data = await SalesDataService.GetOrderAsync(id);
            if (data == null)
                return Content("Không tìm thấy đơn hàng");

            return PartialView(data);
        }

        [HttpPost]
        public async Task<IActionResult> Accept(int id, string submit = "")
        {
            bool result = await SalesDataService.AcceptOrderAsync(id, GetCurrentEmployeeID());
            if (!result)
                return Content("Không thể duyệt đơn hàng");

            return RedirectToAction("Detail", new { id });
        }

        [HttpGet]
        public async Task<IActionResult> Shipping(int id)
        {
            ViewBag.Title = "Chuyển giao hàng";

            var data = await SalesDataService.GetOrderAsync(id);
            if (data == null)
                return Content("Không tìm thấy đơn hàng");

            return PartialView(data);
        }

        [HttpPost]
        public async Task<IActionResult> Shipping(int id, int shipperID)
        {
            if (shipperID <= 0)
                return Content("Vui lòng chọn người giao hàng");

            bool result = await SalesDataService.ShipOrderAsync(id, shipperID);
            if (!result)
                return Content("Không thể chuyển giao hàng");

            return RedirectToAction("Detail", new { id });
        }

        [HttpGet]
        public async Task<IActionResult> Finish(int id)
        {
            ViewBag.Title = "Hoàn tất đơn hàng";

            var data = await SalesDataService.GetOrderAsync(id);
            if (data == null)
                return Content("Không tìm thấy đơn hàng");

            return PartialView(data);
        }

        [HttpPost]
        public async Task<IActionResult> Finish(int id, string submit = "")
        {
            bool result = await SalesDataService.CompleteOrderAsync(id);
            if (!result)
                return Content("Không thể hoàn tất đơn hàng");

            return RedirectToAction("Detail", new { id });
        }

        [HttpGet]
        public async Task<IActionResult> Reject(int id)
        {
            ViewBag.Title = "Từ chối đơn hàng";

            var data = await SalesDataService.GetOrderAsync(id);
            if (data == null)
                return Content("Không tìm thấy đơn hàng");

            return PartialView(data);
        }

        [HttpPost]
        public async Task<IActionResult> Reject(int id, string submit = "")
        {
            bool result = await SalesDataService.RejectOrderAsync(id, GetCurrentEmployeeID());
            if (!result)
                return Content("Không thể từ chối đơn hàng");

            return RedirectToAction("Detail", new { id });
        }

        [HttpGet]
        public async Task<IActionResult> Cancel(int id)
        {
            ViewBag.Title = "Hủy đơn hàng";

            var data = await SalesDataService.GetOrderAsync(id);
            if (data == null)
                return Content("Không tìm thấy đơn hàng");

            return PartialView(data);
        }

        [HttpPost]
        public async Task<IActionResult> Cancel(int id, string submit = "")
        {
            bool result = await SalesDataService.CancelOrderAsync(id, GetCurrentEmployeeID());
            if (!result)
                return Content("Không thể hủy đơn hàng");

            return RedirectToAction("Detail", new { id });
        }

        // ===== XÓA ĐƠN HÀNG =====

        [HttpGet]
        [Authorize(Roles = WebUserRoles.Administrator)]
        public async Task<IActionResult> Delete(int id)
        {
            ViewBag.Title = "Xóa đơn hàng";

            var data = await SalesDataService.GetOrderAsync(id);
            if (data == null)
                return Content("Không tìm thấy đơn hàng");

            return PartialView(data);
        }

        [HttpPost]
        [Authorize(Roles = WebUserRoles.Administrator)]
        public async Task<IActionResult> DeleteData(int id)
        {
            bool result = await SalesDataService.DeleteOrderAsync(id);
            if (!result)
                return Content("Không thể xóa đơn hàng. Chỉ được xóa khi đơn hàng ở trạng thái New.");

            return RedirectToAction("Index");
        }
    }
}