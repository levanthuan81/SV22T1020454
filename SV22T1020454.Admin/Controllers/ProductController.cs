using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SV22T1020454.BusinessLayers;
using SV22T1020454.Models.Catalog;
using SV22T1020454.Models.Common;

namespace SV22T1020454.Admin.Controllers
{
    [Authorize(Roles = WebUserRoles.DataManager + "," + WebUserRoles.Administrator)]
    public class ProductController : Controller
    {
        private async Task PrepareSelectListsAsync()
        {
            var categories = await CatalogDataService.ListCategoriesAsync(new PaginationSearchInput()
            {
                Page = 1,
                PageSize = ApplicationContext.PageSize,
                SearchValue = ""
            });

            var suppliers = await PartnerDataService.ListSuppliersAsync(new PaginationSearchInput()
            {
                Page = 1,
                PageSize = ApplicationContext.PageSize,
                SearchValue = ""
            });

            ViewBag.Categories = new SelectList(categories.DataItems, "CategoryID", "CategoryName");
            ViewBag.Suppliers = new SelectList(suppliers.DataItems, "SupplierID", "SupplierName");
        }
        /// <summary>
        /// Danh sách sản phẩm 
        /// </summary>
        /// <returns></returns>
        public async Task<IActionResult> Index()
        {
            var input = ApplicationContext.GetSessionData<ProductSearchInput>("ProductSearchInput");
            if (input == null)
                input = new ProductSearchInput()
                {
                    Page = 1,
                    PageSize = ApplicationContext.PageSize,
                    SearchValue = ""
                };

            ViewBag.Title = "Quản lý Mặt hàng";
            await PrepareSelectListsAsync();
            return View(input);
        }
        /// <summary>
        /// Tìm kiếm sản phẩm 
        /// </summary>
        /// <param name="input"></param>
        /// <returns></returns>
        public async Task<IActionResult> Search(ProductSearchInput input)
        {
            if (input.Page < 1)
                input.Page = 1;

            if (input.PageSize <= 0)
                input.PageSize = ApplicationContext.PageSize;

            input.SearchValue ??= "";

            var result = await CatalogDataService.ListProductsAsync(input);
            ApplicationContext.SetSessionData("ProductSearchInput", input);

            return PartialView(result);
        }

        public async Task<IActionResult> Detail(int id)
        {
            ViewBag.Title = "Chi tiết sản phẩm";

            var data = await CatalogDataService.GetProductAsync(id);
            if (data == null)
                return RedirectToAction("Index");

            ViewBag.ProductID = id;

            // Tên loại hàng
            if (data.CategoryID.HasValue && data.CategoryID.Value > 0)
            {
                var category = await CatalogDataService.GetCategoryAsync(data.CategoryID.Value);
                ViewBag.CategoryName = category?.CategoryName ?? "";
            }
            else
            {
                ViewBag.CategoryName = "";
            }

            // Tên nhà cung cấp
            if (data.SupplierID.HasValue && data.SupplierID.Value > 0)
            {
                var suppliers = await PartnerDataService.ListSuppliersAsync(new PaginationSearchInput()
                {
                    Page = 1,
                    PageSize = 1000,
                    SearchValue = ""
                });

                ViewBag.SupplierName = suppliers.DataItems
                                                .FirstOrDefault(x => x.SupplierID == data.SupplierID.Value)
                                                ?.SupplierName ?? "";
            }
            else
            {
                ViewBag.SupplierName = "";
            }

            // Thuộc tính và ảnh của sản phẩm
            ViewBag.Attributes = await CatalogDataService.ListAttributesAsync(id);
            ViewBag.Photos = await CatalogDataService.ListPhotosAsync(id);

            return View(data);
        }

        public async Task<IActionResult> Create()
        {
            ViewBag.Title = "Bổ sung mặt hàng";
            await PrepareSelectListsAsync();

            var model = new Product()
            {
                ProductID = 0,
                Price = 0,
                IsSelling = true,
                Photo = ""
            };

            return View("Edit", model);
        }

        public async Task<IActionResult> Edit(int id)
        {
            ViewBag.Title = "Cập nhật mặt hàng";
            await PrepareSelectListsAsync();

            var data = await CatalogDataService.GetProductAsync(id);
            if (data == null)
                return RedirectToAction("Index");

            ViewBag.ProductID = id;
            ViewBag.Attributes = await CatalogDataService.ListAttributesAsync(id);
            ViewBag.Photos = await CatalogDataService.ListPhotosAsync(id);

            return View(data);
        }


        [HttpPost]
        public async Task<IActionResult> SaveData(Product data, IFormFile? uploadPhoto)
        {
            ViewBag.Title = data.ProductID == 0 ? "Bổ sung mặt hàng" : "Cập nhật mặt hàng";
            await PrepareSelectListsAsync();

            if (string.IsNullOrWhiteSpace(data.ProductName))
                ModelState.AddModelError(nameof(data.ProductName), "Vui lòng nhập tên mặt hàng");

            if (!data.CategoryID.HasValue || data.CategoryID <= 0)
                ModelState.AddModelError(nameof(data.CategoryID), "Vui lòng chọn loại hàng");

            if (!data.SupplierID.HasValue || data.SupplierID <= 0)
                ModelState.AddModelError(nameof(data.SupplierID), "Vui lòng chọn nhà cung cấp");

            if (string.IsNullOrWhiteSpace(data.Unit))
                ModelState.AddModelError(nameof(data.Unit), "Vui lòng nhập đơn vị tính");

            if (data.Price < 0)
                ModelState.AddModelError(nameof(data.Price), "Giá bán không được âm");

            if (string.IsNullOrEmpty(data.ProductDescription))
                data.ProductDescription = "";

            if (!ModelState.IsValid)
            {
                if (data.ProductID > 0)
                {
                    ViewBag.ProductID = data.ProductID;
                    ViewBag.Attributes = await CatalogDataService.ListAttributesAsync(data.ProductID);
                    ViewBag.Photos = await CatalogDataService.ListPhotosAsync(data.ProductID);
                }

                return View("Edit", data);
            }

            if (uploadPhoto != null && uploadPhoto.Length > 0)
            {
                string folder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "products");
                Directory.CreateDirectory(folder);

                string fileName = $"{DateTime.Now.Ticks}{Path.GetExtension(uploadPhoto.FileName)}";
                string filePath = Path.Combine(folder, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await uploadPhoto.CopyToAsync(stream);
                }

                data.Photo = fileName;
            }

            if (data.ProductID == 0)
                await CatalogDataService.AddProductAsync(data);
            else
                await CatalogDataService.UpdateProductAsync(data);

            return RedirectToAction("Index");
        }


        [HttpPost]
        public async Task<IActionResult> SavePhoto(ProductPhoto data, IFormFile? uploadPhoto)
        {
            ViewBag.Title = data.PhotoID == 0 ? "Bổ sung ảnh" : "Cập nhật ảnh";

            if (data.ProductID <= 0)
                return RedirectToAction("Index");

            if (data.DisplayOrder <= 0)
                ModelState.AddModelError(nameof(data.DisplayOrder), "Thứ tự hiển thị phải lớn hơn 0");

            if (string.IsNullOrWhiteSpace(data.Description))
                data.Description = "";

            // Khi thêm mới thì bắt buộc phải chọn ảnh
            if (data.PhotoID == 0 && (uploadPhoto == null || uploadPhoto.Length == 0))
                ModelState.AddModelError("uploadPhoto", "Vui lòng chọn ảnh cần tải lên");

            if (!ModelState.IsValid)
                return View("EditPhoto", data);

            // Nếu có upload file mới
            if (uploadPhoto != null && uploadPhoto.Length > 0)
            {
                string folder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "products");
                Directory.CreateDirectory(folder);

                string fileName = $"{DateTime.Now.Ticks}{Path.GetExtension(uploadPhoto.FileName)}";
                string filePath = Path.Combine(folder, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await uploadPhoto.CopyToAsync(stream);
                }

                data.Photo = fileName;
            }

            if (data.PhotoID == 0)
                await CatalogDataService.AddPhotoAsync(data);
            else
                await CatalogDataService.UpdatePhotoAsync(data);

            return Redirect(Url.Action("Edit", "Product", new { id = data.ProductID }) + "#photos");
        }



        public async Task<IActionResult> Delete(int id)
        {
            if (Request.Method == "POST")
            {
                await CatalogDataService.DeleteProductAsync(id);
                return RedirectToAction("Index");
            }

            ViewBag.Title = "Xóa mặt hàng";

            var data = await CatalogDataService.GetProductAsync(id);
            if (data == null)
                return RedirectToAction("Index");

            ViewBag.AllowDelete = !(await CatalogDataService.IsUsedProductAsync(id));
            return View(data);
        }

        public async Task<IActionResult> ListAttribute(int id)
        {
            ViewBag.Title = "Thuộc tính mặt hàng";
            ViewBag.ProductID = id;

            var data = await CatalogDataService.ListAttributesAsync(id);
            return View(data);
        }


        public IActionResult CreateAttribute(int id)
        {
            ViewBag.Title = "Bổ sung thuộc tính";

            var model = new ProductAttribute()
            {
                AttributeID = 0,
                ProductID = id,
                DisplayOrder = 1
            };

            return View("EditAttribute", model);
        }

        public async Task<IActionResult> EditAttribute(int id, long attribute)
        {
            ViewBag.Title = "Cập nhật thuộc tính";

            var data = await CatalogDataService.GetAttributeAsync(attribute);
            if (data == null || data.ProductID != id)
                return Redirect(Url.Action("Edit", "Product", new { id }) + "#attributes");

            return View(data);
        }


        [HttpPost]
        public async Task<IActionResult> SaveAttribute(ProductAttribute data)
        {
            ViewBag.Title = data.AttributeID == 0 ? "Bổ sung thuộc tính" : "Cập nhật thuộc tính";

            if (data.ProductID <= 0)
                return RedirectToAction("Index");

            if (string.IsNullOrWhiteSpace(data.AttributeName))
                ModelState.AddModelError(nameof(data.AttributeName), "Tên thuộc tính không được để trống");

            if (string.IsNullOrWhiteSpace(data.AttributeValue))
                ModelState.AddModelError(nameof(data.AttributeValue), "Giá trị thuộc tính không được để trống");

            if (data.DisplayOrder <= 0)
                ModelState.AddModelError(nameof(data.DisplayOrder), "Thứ tự hiển thị phải lớn hơn 0");

            if (!ModelState.IsValid)
                return View("EditAttribute", data);

            if (data.AttributeID == 0)
                await CatalogDataService.AddAttributeAsync(data);
            else
                await CatalogDataService.UpdateAttributeAsync(data);

            return Redirect(Url.Action("Edit", "Product", new { id = data.ProductID }) + "#attributes");
        }
        [HttpGet]
        public async Task<IActionResult> DeleteAttribute(int id, long attribute)
        {
            ViewBag.Title = "Xóa thuộc tính";

            var data = await CatalogDataService.GetAttributeAsync(attribute);
            if (data == null || data.ProductID != id)
                return Redirect(Url.Action("Edit", "Product", new { id }) + "#attributes");

            return View(data);
        }

        [HttpPost]
        public async Task<IActionResult> DeleteAttribute(int productID, long attributeID, string submit = "")
        {
            await CatalogDataService.DeleteAttributeAsync(attributeID);
            return Redirect(Url.Action("Edit", "Product", new { id = productID }) + "#attributes");
        }



        //======================


        public async Task<IActionResult> ListPhoto(int id)
        {
            ViewBag.Title = "Hình ảnh mặt hàng";
            ViewBag.ProductID = id;

            var data = await CatalogDataService.ListPhotosAsync(id);
            return View(data);
        }

        public IActionResult CreatePhoto(int id)
        {
            ViewBag.Title = "Bổ sung ảnh";

            var model = new ProductPhoto()
            {
                PhotoID = 0,
                ProductID = id,
                Photo = "",
                Description = "",
                DisplayOrder = 1,
                IsHidden = false
            };

            return View("EditPhoto", model);
        }

        public async Task<IActionResult> EditPhoto(int id, long photoId)
        {
            ViewBag.Title = "Cập nhật ảnh";

            var data = await CatalogDataService.GetPhotoAsync(photoId);
            if (data == null || data.ProductID != id)
                return Redirect(Url.Action("Edit", "Product", new { id }) + "#photos");

            return View("EditPhoto", data);
        }

        [HttpGet]
        public async Task<IActionResult> DeletePhoto(int id, long photoId)
        {
            ViewBag.Title = "Xóa ảnh";

            var data = await CatalogDataService.GetPhotoAsync(photoId);
            if (data == null || data.ProductID != id)
                return Redirect(Url.Action("Edit", "Product", new { id }) + "#photos");

            return View(data);
        }
        [HttpPost]
        public async Task<IActionResult> DeletePhoto(int productID, long photoID, string submit = "")
        {
            await CatalogDataService.DeletePhotoAsync(photoID);
            return Redirect(Url.Action("Edit", "Product", new { id = productID }) + "#photos");
        }
    }
}