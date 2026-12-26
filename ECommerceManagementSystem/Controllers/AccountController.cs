
using ECommerceManagementSystem.Models;
using ECommerceManagementSystem.Services;
using ECommerceManagementSystem.Data;

using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.DataProtection;

namespace ECommerceManagementSystem.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly IDataProtector _passwordProtector;
        private readonly ApplicationDbContext _context;
        private readonly OtpService _otpService;
        private readonly IEmailService _emailService;

        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            IEmailService emailService,
            IDataProtectionProvider dataProtectionProvider,
            ApplicationDbContext context,
            OtpService otpService,
            RoleManager<IdentityRole> roleManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _emailService = emailService;
            _context = context;
            _otpService = otpService;
            _roleManager = roleManager;

            _passwordProtector =
                dataProtectionProvider.CreateProtector(
                    "ShopEase.PendingRegistration.Password");
        }

        // ================= REGISTER GET =================

        [HttpGet]
        public IActionResult Register()
        {
            return View(new RegisterViewModel());
        }

        // ================= REGISTER POST =================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            if (model.VerificationMethod != "Email" &&
                model.VerificationMethod != "SMS")
            {
                ModelState.AddModelError(
                    "VerificationMethod",
                    "Please select a valid verification method.");

                return View(model);
            }

            var existingEmail =
                await _userManager.FindByEmailAsync(model.Email);

            if (existingEmail != null)
            {
                ModelState.AddModelError(
                    "Email",
                    "This email is already registered.");

                return View(model);
            }

            var existingPhone = await _userManager.Users
                .AnyAsync(u => u.PhoneNumber == model.PhoneNumber);

            if (existingPhone)
            {
                ModelState.AddModelError(
                    "PhoneNumber",
                    "This mobile number is already registered.");

                return View(model);
            }

            // SMS gateway is not configured yet
            if (model.VerificationMethod == "SMS")
            {
                ModelState.AddModelError(
                    "VerificationMethod",
                    "SMS OTP service is not configured yet. Please select Email OTP.");

                return View(model);
            }

            // Remove previous pending registration
            var oldPending = await _context.PendingRegistrations
                .Where(p => p.Email == model.Email)
                .ToListAsync();

            _context.PendingRegistrations.RemoveRange(oldPending);

            // Generate OTP
            string otp = _otpService.GenerateOtp();

            var pendingRegistration = new PendingRegistration
            {
                FullName = model.FullName,
                Email = model.Email,
                PhoneNumber = model.PhoneNumber,

                ProtectedPassword =
                    _passwordProtector.Protect(model.Password),

                VerificationMethod = model.VerificationMethod,

                OtpHash = _otpService.HashOtp(otp),

                OtpExpiry = DateTime.UtcNow.AddMinutes(5),
                LastOtpSentAt = DateTime.UtcNow,
                FailedAttempts = 0,

                VerificationToken = Guid.NewGuid()
            };

            _context.PendingRegistrations.Add(pendingRegistration);

            await _context.SaveChangesAsync();

            string subject = "ShopEase - Registration OTP";

            string message = $@"
                <h2>Welcome to ShopEase!</h2>
                <p>Your registration OTP is:</p>
                <h1>{otp}</h1>
                <p>This OTP is valid for 5 minutes.</p>
                <p>Please do not share this OTP with anyone.</p>
                <p>Regards,<br/>ShopEase Team</p>
            ";

            try
            {
                await _emailService.SendEmailAsync(
                    model.Email,
                    subject,
                    message);
            }
            catch
            {
                _context.PendingRegistrations.Remove(
                    pendingRegistration);

                await _context.SaveChangesAsync();

                ModelState.AddModelError(
                    "",
                    "Unable to send OTP. Please check your email settings and try again.");

                return View(model);
            }

            TempData["SuccessMessage"] =
                "OTP has been sent to your email.";

            return RedirectToAction(
                "VerifyRegistrationOtp",
                new
                {
                    token = pendingRegistration.VerificationToken
                });
        }

        // ================= VERIFY OTP GET =================

        [HttpGet]
        public async Task<IActionResult> VerifyRegistrationOtp(Guid token)
        {
            if (token == Guid.Empty)
                return RedirectToAction("Register");

            var pending = await _context.PendingRegistrations
                .FirstOrDefaultAsync(
                    p => p.VerificationToken == token);

            if (pending == null)
                return RedirectToAction("Register");

            ViewBag.ResendCooldownSeconds = Math.Max(
                0,
                60 - (int)(DateTime.UtcNow - pending.LastOtpSentAt).TotalSeconds
            );

            var model = new VerifyRegistrationOtpViewModel
            {
                VerificationToken = token
            };

            return View(model);
        }

        // ================= RESEND REGISTRATION OTP =================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResendRegistrationOtp(Guid token)
        {
            var pending = await _context.PendingRegistrations
                .FirstOrDefaultAsync(p => p.VerificationToken == token);

            if (pending == null)
            {
                TempData["ErrorMessage"] =
                    "Registration session expired. Please register again.";

                return RedirectToAction("Register");
            }

            // 60 seconds cooldown
            var secondsPassed =
                (DateTime.UtcNow - pending.LastOtpSentAt).TotalSeconds;

            if (secondsPassed < 60)
            {
                int remainingSeconds =
                    60 - (int)secondsPassed;

                TempData["ErrorMessage"] =
                    $"Please wait {remainingSeconds} seconds before requesting another OTP.";

                return RedirectToAction(
                    "VerifyRegistrationOtp",
                    new { token = token });
            }

            // Generate new OTP
            string newOtp = _otpService.GenerateOtp();

            string subject = "ShopEase - New Registration OTP";

            string message = $@"
                <h2>ShopEase Registration Verification</h2>
                <p>Your new OTP is:</p>
                <h1>{newOtp}</h1>
                <p>This OTP is valid for 5 minutes.</p>
                <p>Your previous OTP is no longer valid.</p>
                <p>Please do not share this OTP with anyone.</p>
                <p>Regards,<br/>ShopEase Team</p>
            ";

            try
            {
                await _emailService.SendEmailAsync(
                    pending.Email,
                    subject,
                    message);
            }
            catch
            {
                TempData["ErrorMessage"] =
                    "Unable to resend OTP. Please try again.";

                return RedirectToAction(
                    "VerifyRegistrationOtp",
                    new { token = token });
            }

            // Update OTP details
            pending.OtpHash = _otpService.HashOtp(newOtp);
            pending.OtpExpiry = DateTime.UtcNow.AddMinutes(5);
            pending.LastOtpSentAt = DateTime.UtcNow;
            pending.FailedAttempts = 0;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "A new OTP has been sent to your email.";

            return RedirectToAction(
                "VerifyRegistrationOtp",
                new { token = token });
        }

        // ================= VERIFY OTP POST =================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VerifyRegistrationOtp(
            VerifyRegistrationOtpViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var pending = await _context.PendingRegistrations
                .FirstOrDefaultAsync(
                    p => p.VerificationToken == model.VerificationToken);

            if (pending == null)
            {
                ModelState.AddModelError(
                    "",
                    "Registration session expired. Please register again.");

                return View(model);
            }

            if (DateTime.UtcNow > pending.OtpExpiry)
            {
                _context.PendingRegistrations.Remove(pending);
                await _context.SaveChangesAsync();

                ModelState.AddModelError(
                    "",
                    "OTP expired. Please register again.");

                return View(model);
            }

            if (pending.FailedAttempts >= 5)
            {
                _context.PendingRegistrations.Remove(pending);
                await _context.SaveChangesAsync();

                ModelState.AddModelError(
                    "",
                    "Too many incorrect attempts. Please register again.");

                return View(model);
            }

            bool isValidOtp = _otpService.VerifyOtp(
                pending.OtpHash,
                model.Otp);

            if (!isValidOtp)
            {
                pending.FailedAttempts++;
                await _context.SaveChangesAsync();

                ModelState.AddModelError(
                    "",
                    "Incorrect OTP. Please try again.");

                return View(model);
            }

            // Check email and mobile again
            if (await _userManager.FindByEmailAsync(pending.Email) != null ||
                await _userManager.Users.AnyAsync(
                    u => u.PhoneNumber == pending.PhoneNumber))
            {
                _context.PendingRegistrations.Remove(pending);
                await _context.SaveChangesAsync();

                ModelState.AddModelError(
                    "",
                    "Email or mobile number is already registered.");

                return View(model);
            }

            // Generate Customer Code after verification
            var lastCustomer = await _userManager.Users
                .Where(u => u.CustomerCode != null)
                .OrderByDescending(u => u.CustomerCode)
                .FirstOrDefaultAsync();

            int nextNumber = 1;

            if (lastCustomer != null &&
                int.TryParse(
                    lastCustomer.CustomerCode!.Replace("CUS-", ""),
                    out int lastNumber))
            {
                nextNumber = lastNumber + 1;
            }

            string customerCode = $"CUS-{nextNumber:D6}";

            string password;

            try
            {
                password = _passwordProtector.Unprotect(
                    pending.ProtectedPassword);
            }
            catch
            {
                ModelState.AddModelError(
                    "",
                    "Registration session is invalid. Please register again.");

                return View(model);
            }

            var user = new ApplicationUser
            {
                FullName = pending.FullName,
                UserName = pending.Email,
                Email = pending.Email,
                PhoneNumber = pending.PhoneNumber,
                CustomerCode = customerCode,
                EmailConfirmed = true
            };

            // Create Customer role if it does not exist
            if (!await _roleManager.RoleExistsAsync("Customer"))
            {
                var roleResult = await _roleManager.CreateAsync(
                    new IdentityRole("Customer"));

                if (!roleResult.Succeeded)
                {
                    foreach (var error in roleResult.Errors)
                    {
                        ModelState.AddModelError(
                            "",
                            error.Description);
                    }

                    return View(model);
                }
            }

            // Create user account
            var result = await _userManager.CreateAsync(
                user,
                password);

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(
                        "",
                        error.Description);
                }

                return View(model);
            }

            // Assign Customer role
            var customerRoleResult = await _userManager.AddToRoleAsync(
                user,
                "Customer");

            if (!customerRoleResult.Succeeded)
            {
                foreach (var error in customerRoleResult.Errors)
                {
                    ModelState.AddModelError(
                        "",
                        error.Description);
                }

                await _userManager.DeleteAsync(user);

                return View(model);
            }

            _context.PendingRegistrations.Remove(pending);
            await _context.SaveChangesAsync();

            await _signInManager.SignInAsync(
                user,
                isPersistent: false);

            TempData["SuccessMessage"] =
                "Registration and email verification successful!";

            return RedirectToAction("Index", "Home");
        }

        // ================= LOGIN GET =================

        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        // ================= LOGIN POST =================


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = await _userManager.Users.FirstOrDefaultAsync(u =>
                u.Email == model.EmailOrPhone ||
                u.PhoneNumber == model.EmailOrPhone);

            if (user == null)
            {
                ModelState.AddModelError(
                    "",
                    "Invalid email/mobile or password.");

                return View(model);
            }

            // Check account activation status
            if (!user.IsActive)
            {
                // Check temporary deactivation expiry
                if (user.DeactivatedUntil.HasValue &&
                    user.DeactivatedUntil.Value <= DateTime.Now)
                {
                    user.IsActive = true;
                    user.DeactivatedUntil = null;

                    var updateResult = await _userManager.UpdateAsync(user);

                    if (!updateResult.Succeeded)
                    {
                        ModelState.AddModelError(
                            "",
                            "Account activation failed. Please contact Admin.");

                        return View(model);
                    }
                }
                else
                {
                    ModelState.AddModelError(
                        "",
                        user.DeactivatedUntil.HasValue
                            ? $"Your account is deactivated until {user.DeactivatedUntil.Value:dd MMM yyyy}."
                            : "Your account has been permanently deactivated. Please contact Admin.");

                    return View(model);
                }
            }

            var result = await _signInManager.PasswordSignInAsync(
                user.UserName!,
                model.Password,
                model.RememberMe,
                lockoutOnFailure: true);

            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "Login successful!";
                return RedirectToAction("Index", "Home");
            }

            ModelState.AddModelError(
                "",
                "Invalid email/mobile or password.");

            return View(model);
        }



        // ================= FORGOT PASSWORD GET =================

        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View();
        }

        // ================= FORGOT PASSWORD POST =================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                ModelState.AddModelError(
                    "",
                    "Please enter your registered email.");

                return View();
            }

            var user = await _userManager.FindByEmailAsync(email);

            if (user == null)
                return RedirectToAction("ForgotPasswordConfirmation");

            var token =
                await _userManager.GeneratePasswordResetTokenAsync(user);

            var resetLink = Url.Action(
                "ResetPassword",
                "Account",
                new
                {
                    email = user.Email,
                    token = token
                },
                Request.Scheme);

            var subject = "ShopEase - Reset Your Password";

            var message = $@"
                <h2>Password Reset Request</h2>
                <p>We received a request to reset your password.</p>
                <p>Click the link below to reset your password:</p>
                <a href='{System.Net.WebUtility.HtmlEncode(resetLink)}'>
                    Reset Password
                </a>
                <p>If you did not request this, please ignore this email.</p>
                <p>Regards,<br/>ShopEase Team</p>
            ";

            await _emailService.SendEmailAsync(
                user.Email!,
                subject,
                message);

            return RedirectToAction("ForgotPasswordConfirmation");
        }

        // ================= FORGOT PASSWORD CONFIRMATION =================

        [HttpGet]
        public IActionResult ForgotPasswordConfirmation()
        {
            return View();
        }

        // ================= RESET PASSWORD GET =================

        [HttpGet]
        public IActionResult ResetPassword(string email, string token)
        {
            if (string.IsNullOrEmpty(email) ||
                string.IsNullOrEmpty(token))
            {
                return BadRequest();
            }

            var model = new ResetPasswordViewModel
            {
                Email = email,
                Token = token
            };

            return View(model);
        }

        // ================= RESET PASSWORD POST =================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(
            ResetPasswordViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user =
                await _userManager.FindByEmailAsync(model.Email);

            if (user == null)
            {
                ModelState.AddModelError(
                    "",
                    "Invalid password reset request.");

                return View(model);
            }

            var result = await _userManager.ResetPasswordAsync(
                user,
                model.Token,
                model.NewPassword);

            if (result.Succeeded)
            {
                TempData["SuccessMessage"] =
                    "Password reset successful. Please login.";

                return RedirectToAction("Login");
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(
                    "",
                    error.Description);
            }

            return View(model);
        }

        // ================= MY PROFILE GET =================

        [HttpGet]
        public async Task<IActionResult> MyProfile()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return RedirectToAction("Login");

            var model = new ProfileViewModel
            {
                FullName = user.FullName,
                Email = user.Email ?? "",
                PhoneNumber = user.PhoneNumber ?? ""
            };

            return View(model);
        }

        // ================= EDIT PROFILE GET =================

        [HttpGet]
        public async Task<IActionResult> EditProfile()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return RedirectToAction("Login");

            var model = new ProfileViewModel
            {
                FullName = user.FullName,
                Email = user.Email ?? "",
                PhoneNumber = user.PhoneNumber ?? ""
            };

            return View(model);
        }

        // ================= EDIT PROFILE POST =================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditProfile(
            ProfileViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return RedirectToAction("Login");

            var existingPhone = await _userManager.Users
                .FirstOrDefaultAsync(u =>
                    u.PhoneNumber == model.PhoneNumber &&
                    u.Id != user.Id);

            if (existingPhone != null)
            {
                ModelState.AddModelError(
                    "PhoneNumber",
                    "This mobile number is already registered.");

                return View(model);
            }

            user.FullName = model.FullName;
            user.PhoneNumber = model.PhoneNumber;

            var result = await _userManager.UpdateAsync(user);

            if (result.Succeeded)
            {
                TempData["SuccessMessage"] =
                    "Profile updated successfully!";

                return RedirectToAction("MyProfile");
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(
                    "",
                    error.Description);
            }

            return View(model);
        }

        // ================= LOGOUT POST =================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();

            TempData["SuccessMessage"] = "Logout successful!";

            return RedirectToAction("Index", "Home");
        }
    }
}
