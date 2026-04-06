using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SV22T1020454.BusinessLayers;
using SV22T1020454.Models.Catalog;
using SV22T1020454.Models.Common;

namespace SV22T1020454.Admin.Controllers
{
    /// <summary>
    /// Thực hiện các chức năng quản lý mặt hàng trong hệ thống,
    /// bao gồm tìm kiếm, thêm mới, cập nhật, xóa mặt hàng,
    /// quản lý thuộc tính và hình ảnh của mặt hàng.
    /// </summary>
    [Authorize(Roles = WebUserRoles.DataManager + "," + WebUserRoles.Administrator)]
    public class ProductController : Controller
    {
        /// <summary>
        /// Chuẩn bị dữ liệu cho các danh sách chọn trên giao diện mặt hàng,
        /// bao gồm loại hàng và nhà cung cấp.
        /// </summary>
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
        /// Hiển thị giao diện nhập điều kiện tìm kiếm và danh sách mặt hàng.
        /// </summary>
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

        /// <summary>
        /// Hiển thị thông tin chi tiết của một mặt hàng,
        /// bao gồm loại hàng, nhà cung cấp, thuộc tính và hình ảnh.
        /// </summary>
        /// <param name="id">Mã mặt hàng cần xem chi tiết.</param>
        /// <returns>View hiển thị chi tiết mặt hàng.</returns>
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

        /// <summary>
        /// Hiển thị giao diện bổ sung mặt hàng mới.
        /// </summary>
        /// <returns>View nhập thông tin mặt hàng.</returns>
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

        /// <summary>
        /// Hiển thị giao diện cập nhật thông tin mặt hàng.
        /// </summary>
        /// <param name="id">Mã mặt hàng cần cập nhật.</param>
        /// <returns>View cập nhật mặt hàng.</returns>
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

        /// <summary>
        /// Lưu thông tin mặt hàng sau khi thêm mới hoặc cập nhật.
        /// </summary>
        /// <param name="data">Thông tin mặt hàng cần lưu.</param>
        /// <param name="uploadPhoto">File ảnh đại diện của mặt hàng.</param>
        /// <returns>Điều hướng về trang danh sách nếu lưu thành công, ngược lại quay lại form nhập liệu.</returns>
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

        /// <summary>
        /// Lưu thông tin ảnh của mặt hàng sau khi thêm mới hoặc cập nhật.
        /// </summary>
        /// <param name="data">Thông tin ảnh mặt hàng.</param>
        /// <param name="uploadPhoto">File ảnh được tải lên.</param>
        /// <returns>Điều hướng về màn hình cập nhật mặt hàng tại khu vực ảnh.</returns>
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


        /// <summary>
        /// Hiển thị giao diện xác nhận xóa mặt hàng hoặc thực hiện xóa mặt hàng.
        /// </summary>
        /// <param name="id">Mã mặt hàng cần xóa.</param>
        /// <returns>View xác nhận xóa hoặc điều hướng về danh sách.</returns>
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

        /// <summary>
        /// Hiển thị danh sách các thuộc tính của một mặt hàng.
        /// </summary>
        /// <param name="id">Mã mặt hàng.</param>
        /// <returns>View danh sách thuộc tính.</returns>
        public async Task<IActionResult> ListAttribute(int id)
        {
            ViewBag.Title = "Thuộc tính mặt hàng";
            ViewBag.ProductID = id;

            var data = await CatalogDataService.ListAttributesAsync(id);
            return View(data);
        }

        /// <summary>
        /// Hiển thị danh sách các thuộc tính của một mặt hàng.
        /// </summary>
        /// <param name="id">Mã mặt hàng.</param>
        /// <returns>View danh sách thuộc tính.</returns>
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

        /// <summary>
        /// Hiển thị giao diện cập nhật thuộc tính của mặt hàng.
        /// </summary>
        /// <param name="id">Mã mặt hàng.</param>
        /// <param name="attribute">Mã thuộc tính cần cập nhật.</param>
        /// <returns>View cập nhật thuộc tính.</returns>
        public async Task<IActionResult> EditAttribute(int id, long attribute)
        {
            ViewBag.Title = "Cập nhật thuộc tính";

            var data = await CatalogDataService.GetAttributeAsync(attribute);
            if (data == null || data.ProductID != id)
                return Redirect(Url.Action("Edit", "Product", new { id }) + "#attributes");

            return View(data);
        }

        /// <summary>
        /// Lưu thông tin thuộc tính của mặt hàng sau khi thêm mới hoặc cập nhật.
        /// </summary>
        /// <param name="data">Thông tin thuộc tính cần lưu.</param>
        /// <returns>Điều hướng về màn hình cập nhật mặt hàng tại khu vực thuộc tính.</returns>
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

        /// <summary>
        /// Hiển thị giao diện xác nhận xóa thuộc tính của mặt hàng.
        /// </summary>
        /// <param name="id">Mã mặt hàng.</param>
        /// <param name="attribute">Mã thuộc tính cần xóa.</param>
        /// <returns>View xác nhận xóa thuộc tính.</returns>
        [HttpGet]
        public async Task<IActionResult> DeleteAttribute(int id, long attribute)
        {
            ViewBag.Title = "Xóa thuộc tính";

            var data = await CatalogDataService.GetAttributeAsync(attribute);
            if (data == null || data.ProductID != id)
                return Redirect(Url.Action("Edit", "Product", new { id }) + "#attributes");

            return View(data);
        }

        /// <summary>
        /// Thực hiện xóa thuộc tính của mặt hàng.
        /// </summary>
        /// <param name="productID">Mã mặt hàng.</param>
        /// <param name="attributeID">Mã thuộc tính cần xóa.</param>
        /// <param name="submit">Giá trị nút submit.</param>
        /// <returns>Điều hướng về màn hình cập nhật mặt hàng tại khu vực thuộc tính.</returns>
        [HttpPost]
        public async Task<IActionResult> DeleteAttribute(int productID, long attributeID, string submit = "")
        {
            await CatalogDataService.DeleteAttributeAsync(attributeID);
            return Redirect(Url.Action("Edit", "Product", new { id = productID }) + "#attributes");
        }

        /// <summary>
        /// Hiển thị danh sách ảnh của một mặt hàng.
        /// </summary>
        /// <param name="id">Mã mặt hàng.</param>
        /// <returns>View danh sách ảnh.</returns>
        public async Task<IActionResult> ListPhoto(int id)
        {
            ViewBag.Title = "Hình ảnh mặt hàng";
            ViewBag.ProductID = id;

            var data = await CatalogDataService.ListPhotosAsync(id);
            return View(data);
        }

        /// <summary>
        /// Hiển thị giao diện bổ sung ảnh mới cho mặt hàng.
        /// </summary>
        /// <param name="id">Mã mặt hàng.</param>
        /// <returns>View nhập ảnh mặt hàng.</returns>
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

        /// <summary>
        /// Hiển thị giao diện cập nhật ảnh của mặt hàng.
        /// </summary>
        /// <param name="id">Mã mặt hàng.</param>
        /// <param name="photoId">Mã ảnh cần cập nhật.</param>
        /// <returns>View cập nhật ảnh mặt hàng.</returns>
        public async Task<IActionResult> EditPhoto(int id, long photoId)
        {
            ViewBag.Title = "Cập nhật ảnh";

            var data = await CatalogDataService.GetPhotoAsync(photoId);
            if (data == null || data.ProductID != id)
                return Redirect(Url.Action("Edit", "Product", new { id }) + "#photos");

            return View("EditPhoto", data);
        }

        /// <summary>
        /// Hiển thị giao diện xác nhận xóa ảnh của mặt hàng.
        /// </summary>
        /// <param name="id">Mã mặt hàng.</param>
        /// <param name="photoId">Mã ảnh cần xóa.</param>
        /// <returns>View xác nhận xóa ảnh.</returns>
        [HttpGet]
        public async Task<IActionResult> DeletePhoto(int id, long photoId)
        {
            ViewBag.Title = "Xóa ảnh";

            var data = await CatalogDataService.GetPhotoAsync(photoId);
            if (data == null || data.ProductID != id)
                return Redirect(Url.Action("Edit", "Product", new { id }) + "#photos");

            return View(data);
        }
    
        /// <summary>
        /// Thực hiện xóa ảnh của mặt hàng.
        /// </summary>
        /// <param name="productID">Mã mặt hàng.</param>
        /// <param name="photoID">Mã ảnh cần xóa.</param>
        /// <param name="submit">Giá trị nút submit.</param>
        /// <returns>Điều hướng về màn hình cập nhật mặt hàng tại khu vực ảnh.</returns>
        [HttpPost]
        public async Task<IActionResult> DeletePhoto(int productID, long photoID, string submit = "")
        {
            await CatalogDataService.DeletePhotoAsync(photoID);
            return Redirect(Url.Action("Edit", "Product", new { id = productID }) + "#photos");
        }
    }
}