using IS119_CalibrationSystem.Models;
using IS119_CalibrationSystem.Services;
using IS119_CalibrationSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace IS119_CalibrationSystem.Controllers;

public class AccountController(SignInManager<ApplicationUser> signInManager,
    UserManager<ApplicationUser> userManager, IAuditLogService audit) : Controller
{
    [AllowAnonymous, HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");
        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginViewModel());
    }

    [AllowAnonymous, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid) return View(model);

        const string saiThongTin = "Email hoặc mật khẩu không đúng.";
        var user = await userManager.FindByEmailAsync(model.Email);
        if (user is null)
        {
            await audit.LogAsync("DANGNHAP_THATBAI", "TAIKHOAN", null, $"Email không tồn tại: {model.Email}");
            ModelState.AddModelError(string.Empty, saiThongTin);
            return View(model);
        }

        // lockoutOnFailure: sai quá 5 lần (cấu hình trong Program.cs) thì khóa 15 phút.
        var result = await signInManager.PasswordSignInAsync(user, model.Password, model.RememberMe,
            lockoutOnFailure: true);

        if (result.Succeeded)
        {
            // Request này chưa có User mới nên truyền userId rõ ràng.
            await audit.LogAsync("DANGNHAP", "TAIKHOAN", user.Id, "Đăng nhập thành công", user.Id);
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return LocalRedirect(returnUrl);
            return RedirectToAction("Index", "Home");
        }

        if (result.IsLockedOut)
        {
            await audit.LogAsync("DANGNHAP_BIKHOA", "TAIKHOAN", user.Id, "Tài khoản đang bị khóa", user.Id);
            ModelState.AddModelError(string.Empty,
                "Tài khoản đang bị khóa. Vui lòng liên hệ quản trị viên hoặc thử lại sau.");
            return View(model);
        }

        await audit.LogAsync("DANGNHAP_THATBAI", "TAIKHOAN", user.Id, "Sai mật khẩu", user.Id);
        ModelState.AddModelError(string.Empty, saiThongTin);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await audit.LogAsync("DANGXUAT", "TAIKHOAN", userManager.GetUserId(User), "Đăng xuất");
        await signInManager.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous]
    public IActionResult AccessDenied() => View();
}
