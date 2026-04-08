using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SV22T1020454.BusinessLayers;
using SV22T1020454.Models.Catalog;
using SV22T1020454.Models.Common;

namespace SV22T1020454.Shop.Controllers
{
    public class ProductController : Controller
    {
        private const string PRODUCT_SEARCH_CONDITION = "ProductSearchInput";
        private readonly IConfiguration _configuration;

        public ProductController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        private int PageSize
        {
            get
            {
                return int.TryParse(_configuration["PageSize"], out int pageSize) ? pageSize : 12;
            }
        }

        public async Task<IActionResult> Index(int categoryId = 0)
        {
            ViewData["Title"] = "Sản phẩm";

            var input = ApplicationContext.GetSessionData<ProductSearchInput>(PRODUCT_SEARCH_CONDITION);
            if (input == null)
            {
                input = new ProductSearchInput()
                {
                    Page = 1,
                    PageSize = PageSize,
                    SearchValue = "",
                    CategoryID = categoryId,
                    SupplierID = 0,
                    MinPrice = 0,
                    MaxPrice = 0
                };
            }
            else if (categoryId > 0)
            {
                input.CategoryID = categoryId;
                input.Page = 1;
            }

            var categories = await CatalogDataService.ListCategoriesAsync(new PaginationSearchInput()
            {
                Page = 1,
                PageSize = 100,
                SearchValue = ""
            });

            ViewBag.Categories = new SelectList(categories.DataItems, "CategoryID", "CategoryName", input.CategoryID);

            return View(input);
        }

        [HttpGet]
        public async Task<IActionResult> Search(ProductSearchInput input)
        {
            if (input == null)
                input = new ProductSearchInput();

            if (input.Page < 1)
                input.Page = 1;

            if (input.PageSize <= 0)
                input.PageSize = PageSize;

            input.SearchValue ??= "";
            input.SupplierID = 0;

            if (input.MinPrice < 0)
                input.MinPrice = 0;

            if (input.MaxPrice < 0)
                input.MaxPrice = 0;

            if (input.MaxPrice > 0 && input.MaxPrice < input.MinPrice)
            {
                decimal temp = input.MinPrice;
                input.MinPrice = input.MaxPrice;
                input.MaxPrice = temp;
            }

            var data = await CatalogDataService.ListSellingProductsAsync(input);

            ApplicationContext.SetSessionData(PRODUCT_SEARCH_CONDITION, input);

            return PartialView("Search", data);
        }

        public IActionResult ClearSearch()
        {
            var input = new ProductSearchInput()
            {
                Page = 1,
                PageSize = PageSize,
                SearchValue = "",
                CategoryID = 0,
                SupplierID = 0,
                MinPrice = 0,
                MaxPrice = 0
            };

            ApplicationContext.SetSessionData(PRODUCT_SEARCH_CONDITION, input);
            return RedirectToAction("Index");
        }

        public async Task<IActionResult> Detail(int id = 0)
        {
            ViewData["Title"] = "Chi tiết sản phẩm";

            if (id <= 0)
                return RedirectToAction("Index");

            var product = await CatalogDataService.GetSellingProductAsync(id);
            if (product == null)
                return RedirectToAction("Index");

            return View(product);
        }
    }
}