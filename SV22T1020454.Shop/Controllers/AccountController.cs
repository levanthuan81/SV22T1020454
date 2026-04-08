using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020454.BusinessLayers;
using SV22T1020454.Models.Partner;
using System.Security.Claims;

namespace SV22T1020454.Shop.Controllers
{
    public class AccountController : Controller
    {
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login()
        {
            ViewData["Title"] = "Đăng nhập";
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> Login(string username, string password)
        {
            ViewData["Title"] = "Đăng nhập";
            ViewBag.Username = username;

            ModelState.Remove("username");
            ModelState.Remove("password");

            if (string.IsNullOrWhiteSpace(username))
                ModelState.AddModelError("username", "Vui lòng nhập email");

            if (string.IsNullOrWhiteSpace(password))
                ModelState.AddModelError("password", "Vui lòng nhập mật khẩu");

            if (!ModelState.IsValid)
                return View();

            var userAccount = await AccountDataService.AuthorizeCustomerAsync(username, password);

            if (userAccount == null)
            {
                ModelState.AddModelError(string.Empty, "Email hoặc mật khẩu không đúng");
                return View();
            }

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, userAccount.UserId),
                new Claim(ClaimTypes.Name, userAccount.DisplayName),
                new Claim(ClaimTypes.Email, userAccount.Email),
                new Claim("UserId", userAccount.UserId),
                new Claim("UserName", userAccount.UserName),
                new Claim("DisplayName", userAccount.DisplayName),
                new Claim("Email", userAccount.Email),
                new Claim("Photo", userAccount.Photo ?? "")
            };

            if (!string.IsNullOrWhiteSpace(userAccount.RoleNames))
            {
                foreach (var role in userAccount.RoleNames.Split(',', StringSplitOptions.RemoveEmptyEntries))
                {
                    claims.Add(new Claim(ClaimTypes.Role, role.Trim()));
                }
            }

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                principal);

            return RedirectToAction("Index", "Home");
        }

        [HttpPost]
        [Authorize]
        public async Task<IActionResult> Logout()
        {
            HttpContext.Session.Clear();
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login");
        }
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Register()
        {
            ViewData["Title"] = "Đăng ký";
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> Register(string email, string password, string confirmPassword)
        {
            ViewData["Title"] = "Đăng ký";
            ViewBag.Email = email;

            ModelState.Remove("email");
            ModelState.Remove("password");
            ModelState.Remove("confirmPassword");

            if (string.IsNullOrWhiteSpace(email))
                ModelState.AddModelError("email", "Vui lòng nhập email");

            if (string.IsNullOrWhiteSpace(password))
                ModelState.AddModelError("password", "Vui lòng nhập mật khẩu");

            if (string.IsNullOrWhiteSpace(confirmPassword))
                ModelState.AddModelError("confirmPassword", "Vui lòng nhập mật khẩu xác nhận");

            if (!string.IsNullOrWhiteSpace(password) &&
                !string.IsNullOrWhiteSpace(confirmPassword) &&
                password != confirmPassword)
            {
                ModelState.AddModelError("confirmPassword", "Mật khẩu xác nhận không đúng");
            }

            if (!string.IsNullOrWhiteSpace(email))
            {
                bool emailExists = await PartnerDataService.ValidateCustomerEmailAsync(email);
                if (emailExists)
                    ModelState.AddModelError("email", "Email này đã được sử dụng");
            }

            if (!ModelState.IsValid)
                return View();

            var customer = new Customer()
            {
                CustomerName = email,
                ContactName = email,
                Province = null,
                Address = "",
                Phone = "",
                Email = email,
                IsLocked = false
            };

            int customerId = await PartnerDataService.RegisterCustomerAsync(customer, password);

            if (customerId <= 0)
            {
                ViewBag.Error = "Đăng ký tài khoản thất bại";
                return View();
            }

            TempData["Success"] = "Đăng ký tài khoản thành công. Vui lòng đăng nhập.";
            return RedirectToAction("Login");
        }

        [HttpGet]
        [Authorize]
        public IActionResult ChangePassword()
        {
            ViewData["Title"] = "Đổi mật khẩu";
            return View();
        }

        [HttpPost]
        [Authorize]
        public async Task<IActionResult> ChangePassword(string oldPassword, string newPassword, string confirmPassword)
        {
            ViewData["Title"] = "Đổi mật khẩu";

            ModelState.Remove("oldPassword");
            ModelState.Remove("newPassword");
            ModelState.Remove("confirmPassword");

            if (string.IsNullOrWhiteSpace(oldPassword))
                ModelState.AddModelError("oldPassword", "Vui lòng nhập mật khẩu cũ");

            if (string.IsNullOrWhiteSpace(newPassword))
                ModelState.AddModelError("newPassword", "Vui lòng nhập mật khẩu mới");

            if (string.IsNullOrWhiteSpace(confirmPassword))
                ModelState.AddModelError("confirmPassword", "Vui lòng nhập lại mật khẩu mới");

            if (!ModelState.IsValid)
            {
                ViewBag.Error = "Vui lòng nhập đầy đủ thông tin";
                return View();
            }

            if (newPassword != confirmPassword)
            {
                ModelState.AddModelError("confirmPassword", "Mật khẩu xác nhận không đúng");
                return View();
            }

            string userName = User.FindFirst(ClaimTypes.Email)?.Value
                              ?? User.FindFirst("Email")?.Value
                              ?? "";

            if (string.IsNullOrWhiteSpace(userName))
            {
                ViewBag.Error = "Không xác định được tài khoản đăng nhập";
                return View();
            }

            var userAccount = await AccountDataService.AuthorizeCustomerAsync(userName, oldPassword);
            if (userAccount == null)
            {
                ModelState.AddModelError("oldPassword", "Mật khẩu cũ không đúng");
                return View();
            }

            bool result = await AccountDataService.ChangeCustomerPasswordAsync(userName, newPassword);
            if (!result)
            {
                ViewBag.Error = "Đổi mật khẩu thất bại";
                return View();
            }

            ViewBag.Success = "Đổi mật khẩu thành công";
            return View();
        }


        [HttpGet]
        [Authorize]
        public async Task<IActionResult> Profile()
        {
            ViewData["Title"] = "Thông tin cá nhân";

            int customerId = 0;
            int.TryParse(User.FindFirst("UserId")?.Value, out customerId);

            if (customerId <= 0)
            {
                return RedirectToAction("Login");
            }

            var customer = await PartnerDataService.GetCustomerAsync(customerId);
            if (customer == null)
            {
                return RedirectToAction("Login");
            }

            ViewBag.Provinces = await DictionaryDataService.ListProvincesAsync();
            return View(customer);
        }

        [HttpPost]
        [Authorize]
        public async Task<IActionResult> Profile(Customer model)
        {
            ViewData["Title"] = "Thông tin cá nhân";
            ViewBag.Provinces = await DictionaryDataService.ListProvincesAsync();

            int customerId = 0;
            int.TryParse(User.FindFirst("UserId")?.Value, out customerId);

            if (customerId <= 0)
            {
                return RedirectToAction("Login");
            }

            ModelState.Remove("CustomerName");
            ModelState.Remove("ContactName");
            ModelState.Remove("Email");

            if (string.IsNullOrWhiteSpace(model.CustomerName))
                ModelState.AddModelError("CustomerName", "Vui lòng nhập tên khách hàng");

            if (string.IsNullOrWhiteSpace(model.ContactName))
                ModelState.AddModelError("ContactName", "Vui lòng nhập tên giao dịch");

            if (string.IsNullOrWhiteSpace(model.Email))
                ModelState.AddModelError("Email", "Vui lòng nhập email");

            if (!ModelState.IsValid)
            {
                ViewBag.Error = "Vui lòng nhập đầy đủ các thông tin bắt buộc";
                return View(model);
            }

            bool emailExists = await PartnerDataService.ValidateCustomerEmailAsync(model.Email, model.CustomerID);
            if (emailExists)
            {
                ModelState.AddModelError("Email", "Email này đã được sử dụng bởi tài khoản khác");
                return View(model);
            }

            model.CustomerID = customerId;
            model.IsLocked = false;

            bool result = await PartnerDataService.UpdateCustomerAsync(model);
            if (!result)
            {
                ViewBag.Error = "Cập nhật thông tin thất bại";
                return View(model);
            }

            ViewBag.Success = "Cập nhật thông tin thành công";
            return View(model);
        }

        [AllowAnonymous]
        public IActionResult AccessDenied()
        {
            return View();
        }

    }
}