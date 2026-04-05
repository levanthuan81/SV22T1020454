using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020454.BusinessLayers;
using SV22T1020454.Models.Common;
using SV22T1020454.Models.HR;

namespace SV22T1020454.Admin.Controllers
{
    [Authorize]
    public class EmployeeController : Controller
    {
       
        /// <summary>
        /// Danh sách nhân viên
        /// </summary>
        /// <returns></returns>
        [Authorize(Roles = WebUserRoles.Sales + "," + WebUserRoles.Administrator)]
        public IActionResult Index()
        {
            var input = ApplicationContext.GetSessionData<PaginationSearchInput>("EmployeeSearchInput");
            if (input == null)
                input = new PaginationSearchInput()
                {
                    Page = 1,
                    PageSize = ApplicationContext.PageSize,
                    SearchValue = ""
                };

            ViewBag.Title = "Quản lý Nhân viên";
            return View(input);
        }

        /// <summary>
        /// Tìm kiếm nhân viên
        /// </summary>
        /// <param name="input"></param>
        /// <returns></returns>
        [Authorize(Roles = WebUserRoles.Sales + "," + WebUserRoles.Administrator)]
        public async Task<IActionResult> Search(PaginationSearchInput input)
        {
            if (input.Page < 1)
                input.Page = 1;

            if (input.PageSize <= 0)
                input.PageSize = ApplicationContext.PageSize;

            input.SearchValue ??= "";

            var result = await HRDataService.ListEmployeesAsync(input);
            ApplicationContext.SetSessionData("EmployeeSearchInput", input);

            return PartialView(result);
        }

        /// <summary>
        /// Tạo mới 1 nhân viên 
        /// </summary>
        /// <returns></returns>
        [Authorize(Roles = WebUserRoles.Administrator)]
        public IActionResult Create()
        {
            ViewBag.Title = "Thêm nhân viên";
            var model = new Employee()
            {
                EmployeeID = 0,
                IsWorking = true,
                Photo = ""
            };
            return View("Edit", model);
        }

        /// <summary>
       /// Chỉnh sửa 1 nhân viên
       /// </summary>
       /// <param name="id"></param>
       /// <returns></returns>
        [Authorize(Roles = WebUserRoles.Administrator)]
        public async Task<IActionResult> Edit(int id)
        {
            ViewBag.Title = "Cập nhật thông tin nhân viên";

            var data = await HRDataService.GetEmployeeAsync(id);
            if (data == null)
                return RedirectToAction("Index");

            return View(data);
        }

        [HttpPost]
        [Authorize(Roles = WebUserRoles.Administrator)]
        public async Task<IActionResult> SaveData(Employee data, IFormFile? uploadPhoto)
        {
            ViewBag.Title = data.EmployeeID == 0 ? "Thêm nhân viên" : "Cập nhật thông tin nhân viên";

            if (string.IsNullOrWhiteSpace(data.FullName))
                ModelState.AddModelError(nameof(data.FullName), "Vui lòng nhập họ và tên");
            //Kiểm tra ngày có hợp lệ không 
            if (data.BirthDate == null)
                ModelState.AddModelError(nameof(data.BirthDate), "Vui lòng nhập ngày sinh");
            else if (data.BirthDate < new DateTime(1753, 1, 1))
                ModelState.AddModelError(nameof(data.BirthDate), "Ngày sinh không hợp lệ");
            else if (data.BirthDate > DateTime.Today)
                ModelState.AddModelError(nameof(data.BirthDate), "Ngày sinh không được lớn hơn ngày hiện tại");
            //Kiểm tra địa chỉ có hợp lệ không 
            if (string.IsNullOrWhiteSpace(data.Address))
                ModelState.AddModelError(nameof(data.Address), "Vui lòng nhập địa chỉ");

            if (string.IsNullOrWhiteSpace(data.Phone))
                ModelState.AddModelError(nameof(data.Phone), "Vui lòng nhập số điện thoại");

            if (string.IsNullOrWhiteSpace(data.Email))
                ModelState.AddModelError(nameof(data.Email), "Vui lòng nhập email");

            if (!ModelState.IsValid)
                return View("Edit", data);

            if (uploadPhoto != null && uploadPhoto.Length > 0)
            {
                string folder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "employees");
                Directory.CreateDirectory(folder);

                string fileName = $"{DateTime.Now.Ticks}{Path.GetExtension(uploadPhoto.FileName)}";
                string filePath = Path.Combine(folder, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await uploadPhoto.CopyToAsync(stream);
                }

                data.Photo = fileName;
            }

            if (data.EmployeeID == 0)
                await HRDataService.AddEmployeeAsync(data);
            else
                await HRDataService.UpdateEmployeeAsync(data);

            return RedirectToAction("Index");
        }


        [Authorize(Roles = WebUserRoles.Administrator)]
        public async Task<IActionResult> Delete(int id)
        {
            if (Request.Method == "POST")
            {
                await HRDataService.DeleteEmployeeAsync(id);
                return RedirectToAction("Index");
            }

            ViewBag.Title = "Xóa nhân viên";

            var data = await HRDataService.GetEmployeeAsync(id);
            if (data == null)
                return RedirectToAction("Index");

            ViewBag.AllowDelete = !(await HRDataService.IsUsedEmployeeAsync(id));
            return View(data);
        }

        [Authorize(Roles = WebUserRoles.Administrator)]
        public async Task<IActionResult> ChangePassword(int id)
        {
            ViewBag.Title = "Đổi mật khẩu nhân viên";

            var data = await HRDataService.GetEmployeeAsync(id);
            if (data == null)
                return RedirectToAction("Index");

            return View(data);
        }

     
        [Authorize(Roles = WebUserRoles.Administrator)]
        public async Task<IActionResult> ChangeRole(int id)
        {
            ViewBag.Title = "Phân quyền nhân viên";

            var data = await HRDataService.GetEmployeeAsync(id);
            if (data == null)
                return RedirectToAction("Index");

            return View(data);
        }

        [HttpPost]
        [Authorize(Roles = WebUserRoles.Administrator)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(Employee data, string password, string confirmPassword)
        {
            ViewBag.Title = "Đổi mật khẩu nhân viên";

            var employee = await HRDataService.GetEmployeeAsync(data.EmployeeID);
            if (employee == null)
                return RedirectToAction("Index");

            if (string.IsNullOrWhiteSpace(password))
                ModelState.AddModelError("password", "Vui lòng nhập mật khẩu mới");

            if (string.IsNullOrWhiteSpace(confirmPassword))
                ModelState.AddModelError("confirmPassword", "Vui lòng nhập xác nhận mật khẩu");

            if (password != confirmPassword)
                ModelState.AddModelError("confirmPassword", "Mật khẩu xác nhận không khớp");

            if (!ModelState.IsValid)
                return View(employee);

            bool result = await HRDataService.ChangeEmployeePasswordAsync(data.EmployeeID, password);
            if (!result)
            {
                ModelState.AddModelError("", "Đổi mật khẩu thất bại");
                return View(employee);
            }

            return RedirectToAction("Index");
        }
       
        [HttpPost]
        [Authorize(Roles = WebUserRoles.Administrator)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeRole(int employeeID, string[] roles)
        {
            ViewBag.Title = "Phân quyền nhân viên";

            var employee = await HRDataService.GetEmployeeAsync(employeeID);
            if (employee == null)
                return RedirectToAction("Index");

            if (roles == null || roles.Length == 0)
            {
                ModelState.AddModelError("", "Phải chọn ít nhất một quyền");
                return View(employee);
            }

            string roleNames = string.Join(",", roles);

            bool result = await HRDataService.ChangeEmployeeRoleAsync(employeeID, roleNames);
            if (!result)
            {
                ModelState.AddModelError("", "Cập nhật quyền thất bại");
                return View(employee);
            }

            return RedirectToAction("Index");
        }
    }
}