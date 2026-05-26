using LibraryMS.Models;
using LibraryMS.Models.ViewModels;
using LibraryMS.Services;
using LibraryMS.Filters;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using QRCoder;
using System.Text;
using System.Text.Encodings.Web;

namespace LibraryMS.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ILogger<AccountController> _logger;
        private readonly OtpService _otpService;

        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            ILogger<AccountController> logger,
            OtpService otpService)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _logger = logger;
            _otpService = otpService;
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Register()
        {
            return View(new RegisterViewModel());
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = new ApplicationUser
            {
                UserName = model.Email,
                Email = model.Email,
                FirstName = model.FirstName,
                LastName = model.LastName,
                EmailConfirmed = true,
                CreatedAt = DateTime.UtcNow
            };

            var result = await _userManager.CreateAsync(user, model.Password);
            if (result.Succeeded)
            {
                await _userManager.AddToRoleAsync(user, "Member");
                TempData["Success"] = "Account created successfully. Please log in.";
                return RedirectToAction(nameof(Login));
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(model);
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View(new LoginViewModel());
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            var isAjaxRequest = IsAjaxRequest();

            if (!ModelState.IsValid)
            {
                if (isAjaxRequest)
                {
                    return Json(new
                    {
                        success = false,
                        message = "Please fix validation errors and try again."
                    });
                }

                return View(model);
            }

            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user == null)
            {
                if (isAjaxRequest)
                {
                    return Json(new { success = false, message = "Invalid login attempt." });
                }

                ModelState.AddModelError(string.Empty, "Invalid login attempt.");
                return View(model);
            }

            // Keep Identity lockout behavior while deferring sign-in until OTP succeeds.
            if (await _userManager.IsLockedOutAsync(user))
            {
                const string lockoutMessage = "Account locked due to multiple failed attempts.";
                if (isAjaxRequest)
                {
                    return Json(new { success = false, message = lockoutMessage });
                }

                ModelState.AddModelError(string.Empty, lockoutMessage);
                return View(model);
            }

            var isPasswordValid = await _userManager.CheckPasswordAsync(user, model.Password);
            if (!isPasswordValid)
            {
                await _userManager.AccessFailedAsync(user);

                if (await _userManager.IsLockedOutAsync(user))
                {
                    const string lockoutMessage = "Account locked due to multiple failed attempts.";
                    if (isAjaxRequest)
                    {
                        return Json(new { success = false, message = lockoutMessage });
                    }

                    ModelState.AddModelError(string.Empty, lockoutMessage);
                    return View(model);
                }

                if (isAjaxRequest)
                {
                    return Json(new { success = false, message = "Invalid login attempt." });
                }

                ModelState.AddModelError(string.Empty, "Invalid login attempt.");
                return View(model);
            }

            await _userManager.ResetAccessFailedCountAsync(user);

            var challenge = _otpService.GenerateChallenge();

            // Persist pending login state and OTP in session until verification succeeds.
            HttpContext.Session.SetString(OtpService.SessionPendingUserIdKey, user.Id);
            HttpContext.Session.SetString(OtpService.SessionPendingRememberMeKey, model.RememberMe.ToString());
            HttpContext.Session.SetString(OtpService.SessionPendingReturnUrlKey, returnUrl ?? string.Empty);
            HttpContext.Session.SetString(OtpService.SessionCodeKey, challenge.Code);
            HttpContext.Session.SetString(OtpService.SessionExpiryUnixKey, challenge.ExpiresAtUnix.ToString());
            HttpContext.Session.SetString(OtpService.SessionVerifiedKey, bool.FalseString);

            if (isAjaxRequest)
            {
                return Json(new
                {
                    success = true,
                    requiresOtp = true,
                    otpCode = challenge.Code,
                    expiresInSeconds = challenge.ExpiresInSeconds,
                    message = "Verification code generated."
                });
            }

            ModelState.AddModelError(string.Empty, "JavaScript is required for OTP verification on this screen.");
            return View(model);
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VerifyOtp(VerifyOtpViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return Json(new { success = false, message = "Enter a valid 6-digit code." });
            }

            var pendingUserId = HttpContext.Session.GetString(OtpService.SessionPendingUserIdKey);
            var expectedCode = HttpContext.Session.GetString(OtpService.SessionCodeKey);
            var expiryRaw = HttpContext.Session.GetString(OtpService.SessionExpiryUnixKey);

            if (string.IsNullOrWhiteSpace(pendingUserId) || string.IsNullOrWhiteSpace(expectedCode) || !long.TryParse(expiryRaw, out var expiryUnix))
            {
                return Json(new { success = false, message = "Session expired. Please log in again." });
            }

            if (_otpService.IsExpired(expiryUnix))
            {
                HttpContext.Session.Remove(OtpService.SessionCodeKey);
                HttpContext.Session.Remove(OtpService.SessionExpiryUnixKey);
                return Json(new { success = false, expired = true, message = "Code expired. Click Resend." });
            }

            if (!_otpService.IsCodeValid(model.Code, expectedCode))
            {
                return Json(new { success = false, message = "Invalid verification code." });
            }

            var user = await _userManager.FindByIdAsync(pendingUserId);
            if (user == null)
            {
                return Json(new { success = false, message = "User not found. Please log in again." });
            }

            var rememberMeRaw = HttpContext.Session.GetString(OtpService.SessionPendingRememberMeKey);
            var rememberMe = bool.TryParse(rememberMeRaw, out var parsedRememberMe) && parsedRememberMe;

            await _signInManager.SignInAsync(user, isPersistent: rememberMe);
            user.LastLogin = DateTime.UtcNow;
            await _userManager.UpdateAsync(user);

            // Mark OTP completed, then remove one-time pending challenge data.
            HttpContext.Session.SetString(OtpService.SessionVerifiedKey, bool.TrueString);
            HttpContext.Session.Remove(OtpService.SessionPendingUserIdKey);
            HttpContext.Session.Remove(OtpService.SessionPendingRememberMeKey);
            HttpContext.Session.Remove(OtpService.SessionCodeKey);
            HttpContext.Session.Remove(OtpService.SessionExpiryUnixKey);

            var returnUrl = HttpContext.Session.GetString(OtpService.SessionPendingReturnUrlKey);
            HttpContext.Session.Remove(OtpService.SessionPendingReturnUrlKey);

            return Json(new
            {
                success = true,
                redirectUrl = BuildLocalRedirectUrl(returnUrl)
            });
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public IActionResult ResendOtp()
        {
            var pendingUserId = HttpContext.Session.GetString(OtpService.SessionPendingUserIdKey);
            if (string.IsNullOrWhiteSpace(pendingUserId))
            {
                return Json(new { success = false, message = "Session expired. Please log in again." });
            }

            var challenge = _otpService.GenerateChallenge();
            HttpContext.Session.SetString(OtpService.SessionCodeKey, challenge.Code);
            HttpContext.Session.SetString(OtpService.SessionExpiryUnixKey, challenge.ExpiresAtUnix.ToString());
            HttpContext.Session.SetString(OtpService.SessionVerifiedKey, bool.FalseString);

            return Json(new
            {
                success = true,
                otpCode = challenge.Code,
                expiresInSeconds = challenge.ExpiresInSeconds,
                message = "A new verification code has been generated."
            });
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Verify2FA(bool rememberMe, string? returnUrl = null)
        {
            var user = await _signInManager.GetTwoFactorAuthenticationUserAsync();
            if (user == null)
            {
                return RedirectToAction(nameof(Login));
            }

            ViewData["ReturnUrl"] = returnUrl;
            ViewData["RememberMe"] = rememberMe;
            return View(new Verify2FaViewModel());
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Verify2FA(Verify2FaViewModel model, bool rememberMe, string? returnUrl = null)
        {
            if (!ModelState.IsValid && !model.UseRecoveryCode)
            {
                ViewData["ReturnUrl"] = returnUrl;
                ViewData["RememberMe"] = rememberMe;
                return View(model);
            }

            var user = await _signInManager.GetTwoFactorAuthenticationUserAsync();
            if (user == null)
            {
                return RedirectToAction(nameof(Login));
            }

            if (model.UseRecoveryCode)
            {
                if (string.IsNullOrWhiteSpace(model.RecoveryCode))
                {
                    ModelState.AddModelError(string.Empty, "Recovery code is required.");
                    ViewData["ReturnUrl"] = returnUrl;
                    ViewData["RememberMe"] = rememberMe;
                    return View(model);
                }

                var recoveryCode = model.RecoveryCode.Replace(" ", string.Empty);
                var recoveryResult = await _signInManager.TwoFactorRecoveryCodeSignInAsync(recoveryCode);
                if (recoveryResult.Succeeded)
                {
                    return RedirectToLocal(returnUrl);
                }

                ModelState.AddModelError(string.Empty, "Invalid recovery code.");
                ViewData["ReturnUrl"] = returnUrl;
                ViewData["RememberMe"] = rememberMe;
                return View(model);
            }

            var authenticatorCode = model.Code.Replace(" ", string.Empty).Replace("-", string.Empty);
            var result = await _signInManager.TwoFactorAuthenticatorSignInAsync(authenticatorCode, rememberMe, model.RememberMachine);

            if (result.Succeeded)
            {
                return RedirectToLocal(returnUrl);
            }

            ModelState.AddModelError(string.Empty, "Invalid authenticator code.");
            ViewData["ReturnUrl"] = returnUrl;
            ViewData["RememberMe"] = rememberMe;
            return View(model);
        }

        [Authorize]
        [OtpAuthorize]
        [HttpGet]
        public async Task<IActionResult> Enable2FA()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction(nameof(Login));
            }

            var key = await _userManager.GetAuthenticatorKeyAsync(user);
            if (string.IsNullOrEmpty(key))
            {
                await _userManager.ResetAuthenticatorKeyAsync(user);
                key = await _userManager.GetAuthenticatorKeyAsync(user);
            }

            var model = BuildEnable2FaViewModel(user, key!);
            return View(model);
        }

        [Authorize]
        [OtpAuthorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Enable2FA(Enable2FaViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction(nameof(Login));
            }

            if (string.IsNullOrWhiteSpace(model.Code))
            {
                ModelState.AddModelError(string.Empty, "Verification code is required.");
                var existingKey = await _userManager.GetAuthenticatorKeyAsync(user) ?? string.Empty;
                return View(BuildEnable2FaViewModel(user, existingKey));
            }

            var verificationCode = model.Code.Replace(" ", string.Empty).Replace("-", string.Empty);
            var isValid = await _userManager.VerifyTwoFactorTokenAsync(
                user,
                _userManager.Options.Tokens.AuthenticatorTokenProvider,
                verificationCode);

            if (!isValid)
            {
                ModelState.AddModelError(string.Empty, "Invalid verification code.");
                var existingKey = await _userManager.GetAuthenticatorKeyAsync(user) ?? string.Empty;
                return View(BuildEnable2FaViewModel(user, existingKey));
            }

            await _userManager.SetTwoFactorEnabledAsync(user, true);
            var recoveryCodes = await _userManager.GenerateNewTwoFactorRecoveryCodesAsync(user, 8);
            TempData["RecoveryCodes"] = string.Join("|", (recoveryCodes ?? Enumerable.Empty<string>()).Select(c => c ?? string.Empty));
            TempData["Success"] = "Two-factor authentication enabled.";

            return RedirectToAction(nameof(RecoveryCodes));
        }

        [Authorize]
        [OtpAuthorize]
        [HttpGet]
        public IActionResult RecoveryCodes()
        {
            var codesRaw = TempData["RecoveryCodes"] as string;
            if (string.IsNullOrWhiteSpace(codesRaw))
            {
                TempData["Error"] = "Recovery codes are only shown once. Regenerate to view new codes.";
                return RedirectToAction(nameof(SecuritySettings));
            }

            var model = new RecoveryCodesViewModel
            {
                RecoveryCodes = codesRaw.Split('|', StringSplitOptions.RemoveEmptyEntries).ToList()
            };

            return View(model);
        }

        [Authorize]
        [OtpAuthorize]
        [HttpGet]
        public async Task<IActionResult> SecuritySettings()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction(nameof(Login));
            }

            var model = new SecuritySettingsViewModel
            {
                IsTwoFactorEnabled = await _userManager.GetTwoFactorEnabledAsync(user),
                RecoveryCodesCount = await _userManager.CountRecoveryCodesAsync(user)
            };

            return View(model);
        }

        [Authorize]
        [OtpAuthorize]
        [HttpGet]
        public async Task<IActionResult> ManageProfile()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction(nameof(Login));
            }

            return View(BuildManageProfileViewModel(user));
        }

        [Authorize]
        [OtpAuthorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ManageProfile(ManageProfileViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction(nameof(Login));
            }

            user.FirstName = model.FirstName.Trim();
            user.LastName = model.LastName.Trim();
            user.PhoneNumber = string.IsNullOrWhiteSpace(model.PhoneNumber) ? string.Empty : model.PhoneNumber.Trim();

            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }

                return View(BuildManageProfileViewModel(user));
            }

            await _signInManager.RefreshSignInAsync(user);
            TempData["Success"] = "Profile updated successfully.";
            return RedirectToAction(nameof(ManageProfile));
        }

        [Authorize]
        [OtpAuthorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RegenerateRecoveryCodes()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction(nameof(Login));
            }

            if (!await _userManager.GetTwoFactorEnabledAsync(user))
            {
                TempData["Error"] = "Enable 2FA before generating recovery codes.";
                return RedirectToAction(nameof(SecuritySettings));
            }

            var recoveryCodes = await _userManager.GenerateNewTwoFactorRecoveryCodesAsync(user, 8);
            TempData["RecoveryCodes"] = string.Join("|", (recoveryCodes ?? Enumerable.Empty<string>()).Select(c => c ?? string.Empty));
            TempData["Success"] = "Recovery codes regenerated.";

            return RedirectToAction(nameof(RecoveryCodes));
        }

        [Authorize]
        [OtpAuthorize]
        [HttpGet]
        public IActionResult ChangePassword()
        {
            return View(new ChangePasswordViewModel());
        }

        [Authorize]
        [OtpAuthorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction(nameof(Login));
            }

            var result = await _userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }

                return View(model);
            }

            await _signInManager.RefreshSignInAsync(user);
            TempData["Success"] = "Password changed successfully.";
            return RedirectToAction(nameof(SecuritySettings));
        }

        [Authorize]
        [OtpAuthorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();

            // Clear all OTP session state on logout.
            HttpContext.Session.Remove(OtpService.SessionPendingUserIdKey);
            HttpContext.Session.Remove(OtpService.SessionPendingRememberMeKey);
            HttpContext.Session.Remove(OtpService.SessionPendingReturnUrlKey);
            HttpContext.Session.Remove(OtpService.SessionCodeKey);
            HttpContext.Session.Remove(OtpService.SessionExpiryUnixKey);
            HttpContext.Session.Remove(OtpService.SessionVerifiedKey);

            return RedirectToAction(nameof(Login));
        }

        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }

        private IActionResult RedirectToLocal(string? returnUrl)
        {
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction("Dashboard", "Home");
        }

        private string BuildLocalRedirectUrl(string? returnUrl)
        {
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return returnUrl;
            }

            return Url.Action("Dashboard", "Home") ?? "/Home/Dashboard";
        }

        private bool IsAjaxRequest()
        {
            var acceptHeader = Request.Headers.Accept.ToString();
            return string.Equals(Request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.OrdinalIgnoreCase)
                || acceptHeader.Contains("application/json", StringComparison.OrdinalIgnoreCase);
        }

        private Enable2FaViewModel BuildEnable2FaViewModel(ApplicationUser user, string key)
        {
            var email = user.Email ?? user.UserName ?? "user@library.local";
            var encodedIssuer = UrlEncoder.Default.Encode("LibraryMS");
            var encodedEmail = UrlEncoder.Default.Encode(email);
            var authenticatorUri = $"otpauth://totp/{encodedIssuer}:{encodedEmail}?secret={key}&issuer={encodedIssuer}&digits=6";

            using var qrGenerator = new QRCodeGenerator();
            using var qrCodeData = qrGenerator.CreateQrCode(authenticatorUri, QRCodeGenerator.ECCLevel.Q);
            var qrCode = new PngByteQRCode(qrCodeData);
            var qrCodeBytes = qrCode.GetGraphic(20);
            var qrCodeBase64 = Convert.ToBase64String(qrCodeBytes);

            return new Enable2FaViewModel
            {
                SharedKey = FormatKey(key),
                AuthenticatorUri = authenticatorUri,
                QRCodeDataUrl = $"data:image/png;base64,{qrCodeBase64}"
            };
        }

        private ManageProfileViewModel BuildManageProfileViewModel(ApplicationUser user)
        {
            return new ManageProfileViewModel
            {
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email ?? user.UserName ?? string.Empty,
                PhoneNumber = user.PhoneNumber ?? string.Empty,
                CreatedAt = user.CreatedAt,
                LastLogin = user.LastLogin
            };
        }

        private static string FormatKey(string unformattedKey)
        {
            var result = new StringBuilder();
            var currentPosition = 0;
            while (currentPosition + 4 < unformattedKey.Length)
            {
                result.Append(unformattedKey.AsSpan(currentPosition, 4)).Append(' ');
                currentPosition += 4;
            }

            if (currentPosition < unformattedKey.Length)
            {
                result.Append(unformattedKey.AsSpan(currentPosition));
            }

            return result.ToString().ToLowerInvariant();
        }
    }
}
