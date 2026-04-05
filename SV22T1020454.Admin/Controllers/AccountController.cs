using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020454.Admin;
using SV22T1020454.BusinessLayers;
using SV22T1020454.Models.Security;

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

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError("Error", "Vui lòng nhập đầy đủ tên đăng nhập và mật khẩu");
                return View();
            }

            
            var userAccount = await AccountDataService.AuthorizeAsync(username, password);

            if (userAccount == null)
            {
                ModelState.AddModelError("Error", "Tên đăng nhập hoặc mật khẩu không đúng");
                return View();
            }
            //==========NEW=========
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
            //=========================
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
            if (string.IsNullOrWhiteSpace(oldPassword))
                ModelState.AddModelError(nameof(oldPassword), "Vui lòng nhập mật khẩu cũ");

            if (string.IsNullOrWhiteSpace(newPassword))
                ModelState.AddModelError(nameof(newPassword), "Vui lòng nhập mật khẩu mới");

            if (string.IsNullOrWhiteSpace(confirmPassword))
                ModelState.AddModelError(nameof(confirmPassword), "Vui lòng nhập lại mật khẩu mới");

            if (!string.IsNullOrWhiteSpace(newPassword) &&
                !string.IsNullOrWhiteSpace(confirmPassword) &&
                newPassword != confirmPassword)
            {
                ModelState.AddModelError(nameof(confirmPassword), "Mật khẩu xác nhận không đúng");
            }

            if (!ModelState.IsValid)
                return View();

            string userName = User.FindFirst("Email")?.Value ?? "";
            if (string.IsNullOrWhiteSpace(userName))
            {
                ModelState.AddModelError(string.Empty, "Không xác định được tài khoản đăng nhập");
                return View();
            }

            var userAccount = await AccountDataService.AuthorizeAsync(userName, oldPassword);
            if (userAccount == null)
            {
                ModelState.AddModelError(nameof(oldPassword), "Mật khẩu cũ không đúng");
                return View();
            }

            bool result = await AccountDataService.ChangePasswordAsync(userName, newPassword);
            if (!result)
            {
                ModelState.AddModelError(string.Empty, "Đổi mật khẩu thất bại");
                return View();
            }

            ViewBag.Success = "Đổi mật khẩu thành công";
            return View();
        }

        [AllowAnonymous]
        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}