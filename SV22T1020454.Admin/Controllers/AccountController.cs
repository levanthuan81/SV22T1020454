using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020454.BusinessLayers;

namespace SV22T1020454.Admin.Controllers
{
    [Authorize]
    public class AccountController : Controller
    {
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> Login(string username, string password)
        {
            ViewBag.Username = username;
            bool hasError = false;

            if (string.IsNullOrWhiteSpace(username))
            {
                ModelState.AddModelError(nameof(username), "Vui lòng nhập email");
                hasError = true;
            }

            if (string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError(nameof(password), "Vui lòng nhập mật khẩu");
                hasError = true;
            }

            if (hasError)
            {
                ViewBag.ErrorMessage = "Đăng nhập thất bại";
                return View();
            }

            var userAccount = await AccountDataService.AuthorizeAsync(username, password);
            if (userAccount == null)
            {
                ModelState.AddModelError(nameof(password), "Email hoặc mật khẩu không đúng");
                ViewBag.ErrorMessage = "Đăng nhập thất bại";
                return View();
            }

            var userData = new WebUserData()
            {
                UserId = userAccount.UserId,
                UserName = userAccount.UserName,
                DisplayName = userAccount.DisplayName,
                Email = userAccount.Email,
                Photo = string.IsNullOrWhiteSpace(userAccount.Photo) ? "nophoto.png" : userAccount.Photo,
                Roles = string.IsNullOrWhiteSpace(userAccount.RoleNames)
                        ? new List<string>()
                        : userAccount.RoleNames.Split(',')
                                               .Select(r => r.Trim())
                                               .Where(r => !string.IsNullOrWhiteSpace(r))
                                               .ToList()
            };

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                userData.CreatePrincipal()
            );

            return RedirectToAction("Index", "Home");
        }

        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            HttpContext.Session.Clear();
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login");
        }

        [HttpGet]
        public IActionResult ChangePassword()
        {
            return View();
        }
        [HttpPost]
        public async Task<IActionResult> ChangePassword(string oldPassword, string newPassword, string confirmPassword)
        {
            bool hasError = false;

            if (string.IsNullOrWhiteSpace(oldPassword))
            {
                ModelState.AddModelError(nameof(oldPassword), "Vui lòng nhập mật khẩu cũ");
                hasError = true;
            }

            if (string.IsNullOrWhiteSpace(newPassword))
            {
                ModelState.AddModelError(nameof(newPassword), "Vui lòng nhập mật khẩu mới");
                hasError = true;
            }

            if (string.IsNullOrWhiteSpace(confirmPassword))
            {
                ModelState.AddModelError(nameof(confirmPassword), "Vui lòng nhập lại mật khẩu mới");
                hasError = true;
            }

            if (!string.IsNullOrWhiteSpace(newPassword) &&
                !string.IsNullOrWhiteSpace(confirmPassword) &&
                newPassword != confirmPassword)
            {
                ModelState.AddModelError(nameof(confirmPassword), "Mật khẩu xác nhận không đúng");
                hasError = true;
            }

            if (hasError)
            {
                ViewBag.ErrorMessage = "Đổi mật khẩu thất bại";
                return View();
            }

            string email = User.FindFirst("Email")?.Value ?? "";
            if (string.IsNullOrWhiteSpace(email))
            {
                ViewBag.ErrorMessage = "Đổi mật khẩu thất bại";
                return View();
            }

            var userAccount = await AccountDataService.AuthorizeAsync(email, oldPassword);
            if (userAccount == null)
            {
                ModelState.AddModelError(nameof(oldPassword), "Mật khẩu cũ không đúng");
                ViewBag.ErrorMessage = "Đổi mật khẩu thất bại";
                return View();
            }

            bool result = await AccountDataService.ChangePasswordAsync(email, newPassword);
            if (!result)
            {
                ViewBag.ErrorMessage = "Đổi mật khẩu thất bại";
                return View();
            }

            TempData["SuccessMessage"] = "Đổi mật khẩu thành công";
            return RedirectToAction("ChangePassword");
        }

        [AllowAnonymous]
        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}