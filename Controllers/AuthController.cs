using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentManagement.Application.Models;
using StudentManagement.Application.Services;
using StudentManagement.Security;

namespace StudentManagement.Controllers;

public sealed class AuthController(
    IAuthService authService,
    IOtpPasswordResetService otpService,
    IWebHostEnvironment env) : Controller
{
    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;
        return View(new LoginRequest());
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginRequest request, string? returnUrl = null, CancellationToken cancellationToken = default)
    {
        ViewBag.ReturnUrl = returnUrl;
        if (!ModelState.IsValid)
        {
            return View(request);
        }

        var result = await authService.LoginAsync(request, cancellationToken);
        if (!result.Success || string.IsNullOrWhiteSpace(result.Token))
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Đăng nhập thất bại.");
            return View(request);
        }

        AuthCookieHelper.SetJwtCookie(Response, Request, result.Token, result.ExpiresAt);
        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        return RedirectToAction("Index", "Home");
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Register()
    {
        TempData["Error"] = "Chức năng tự đăng ký đã tắt. Tài khoản Sinh viên và Giảng viên do Admin cấp tự động.";
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Register(RegisterRequest request)
    {
        TempData["Error"] = "Chức năng tự đăng ký đã tắt. Tài khoản Sinh viên và Giảng viên do Admin cấp tự động.";
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous]
    [HttpGet, HttpPost]
    public IActionResult Logout()
    {
        AuthCookieHelper.ClearJwtCookie(Response);
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult AccessDenied() => View();

    [AllowAnonymous]
    [HttpGet]
    public IActionResult ForgotPassword()
    {
        ViewBag.Step = "request";
        return View();
    }

    [AllowAnonymous]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgotPassword(string email, CancellationToken cancellationToken = default)
    {
        var (result, otpCode) = await otpService.RequestOtpAsync(email ?? string.Empty, cancellationToken);
        if (!result.Succeeded)
        {
            ViewBag.Step = "request";
            ViewBag.Email = email;
            ViewBag.Error = result.ErrorMessage;
            return View();
        }

        ViewBag.Step = "verify";
        ViewBag.Email = email?.Trim().ToLowerInvariant();
        ViewBag.Notice = "Đã tạo mã OTP xác thực (hiệu lực 10 phút).";
        if (env.IsDevelopment())
        {
            ViewBag.DevOtp = otpCode;
        }
        return View();
    }

    [AllowAnonymous]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPasswordWithOtp(string email, string code, string newPassword, CancellationToken cancellationToken = default)
    {
        var result = await otpService.ResetPasswordWithOtpAsync(email ?? string.Empty, code ?? string.Empty, newPassword ?? string.Empty, cancellationToken);
        if (!result.Succeeded)
        {
            ViewBag.Step = "verify";
            ViewBag.Email = email;
            ViewBag.Error = result.ErrorMessage;
            return View("ForgotPassword");
        }

        TempData["Notice"] = "Đã đặt lại mật khẩu thành công. Vui lòng đăng nhập bằng mật khẩu mới.";
        return RedirectToAction(nameof(Login));
    }
}

