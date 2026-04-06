using Microsoft.AspNetCore.Mvc;
using SV22T1020454.BusinessLayers;
using SV22T1020454.Models.Catalog;
using SV22T1020454.Models.Common;
using System.Diagnostics;

namespace SV22T1020454.Shop.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly IConfiguration _configuration;

        public HomeController(ILogger<HomeController> logger, IConfiguration configuration)
        {
            _logger = logger;
            _configuration = configuration;
        }

        private int PageSize
        {
            get
            {
                return int.TryParse(_configuration["PageSize"], out int pageSize) ? pageSize : 12;
            }
        }

        public async Task<IActionResult> Index(int categoryId = 0, string searchValue = "", int page = 1)
        {
            ViewData["Title"] = "Trang chủ";

            var input = new ProductSearchInput()
            {
                Page = 1,
                PageSize = PageSize,
                SearchValue = "",
                CategoryID = categoryId,
                SupplierID = 0,
                MinPrice = 0,
                MaxPrice = 0
            };

            var products = await CatalogDataService.ListProductsAsync(input);

            var categoryInput = new PaginationSearchInput()
            {
                Page = 1,
                PageSize = 6,
                SearchValue = ""
            };

            var categories = await CatalogDataService.ListCategoriesAsync(categoryInput);

            ViewBag.Categories = categories.DataItems;
            return View(products.DataItems);
        }

        public IActionResult Privacy()
        {
            ViewData["Title"] = "Chính sách riêng tư";
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new SV22T1020454.Shop.Models.ErrorViewModel
            {
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
            });
        }
    }
}