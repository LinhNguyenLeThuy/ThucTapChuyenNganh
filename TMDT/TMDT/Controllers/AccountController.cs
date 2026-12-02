using Microsoft.AspNet.Identity;
using Microsoft.AspNet.Identity.Owin;
using Microsoft.Owin.Security;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using TMDT.Models;

namespace TMDT.Controllers
{
    [Authorize]
    public class AccountController : Controller
    {
        private ApplicationSignInManager _signInManager;
        private ApplicationUserManager _userManager;

        public AccountController()
        {
        }

        public AccountController(ApplicationUserManager userManager, ApplicationSignInManager signInManager )
        {
            UserManager = userManager;
            SignInManager = signInManager;
        }

        public ApplicationSignInManager SignInManager
        {
            get
            {
                return _signInManager ?? HttpContext.GetOwinContext().Get<ApplicationSignInManager>();
            }
            private set 
            { 
                _signInManager = value; 
            }
        }

        public ApplicationUserManager UserManager
        {
            get
            {
                return _userManager ?? HttpContext.GetOwinContext().GetUserManager<ApplicationUserManager>();
            }
            private set
            {
                _userManager = value;
            }
        }

        //
        // GET: /Account/Login
        [AllowAnonymous]
        public ActionResult Login(string returnUrl)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        //
        // POST: /Account/Login
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Login(LoginViewModel model, string returnUrl)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }
            using (var db = new WebTMDTEntities1())
            {
                // 1. Kiểm tra tài khoản Quản trị trực tiếp bằng mật khẩu từ bảng QUAN_TRI 
                var adminUser = db.QUAN_TRI.FirstOrDefault(q => q.Email == model.Email && q.Mat_Khau == model.Password);

                if (adminUser != null)
                {
                    // 1. Tạo Claims (Thông tin người dùng) để lưu vào Cookie
                    var claims = new List<Claim>
    {
        new Claim(ClaimTypes.NameIdentifier, adminUser.Ma_Quan_Tri),
        new Claim(ClaimTypes.Name, adminUser.Ho_Va_Ten),
        new Claim(ClaimTypes.Email, adminUser.Email),
        new Claim(ClaimTypes.Role, "Admin") // Gán quyền Admin
    };

                    var identity = new ClaimsIdentity(claims, DefaultAuthenticationTypes.ApplicationCookie);

                    // 2. Đăng nhập bằng OWIN Authentication Manager (Không dùng SignInManager)
                    AuthenticationManager.SignOut(DefaultAuthenticationTypes.ApplicationCookie);
                    AuthenticationManager.SignIn(new AuthenticationProperties { IsPersistent = model.RememberMe }, identity);

                    // 3. Nạp quyền vào Session như cũ
                    var permissions = GetUserPermissions(model.Email);
                    Session["UserPermissions"] = permissions;

                    Session["AdminId"] = adminUser.Ma_Quan_Tri;
                    Session["AdminName"] = adminUser.Ho_Va_Ten;
                    Session["UserType"] = "Admin";
                    Session["Admin"] = adminUser;

                    if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                    {
                        return Redirect(returnUrl);
                    }
                    return RedirectToAction("Dashboard", "Admin");
                }

                // 2. Nếu không phải Admin, kiểm tra tài khoản Khách hàng
                var customerUser = db.KHACH_HANG.FirstOrDefault(k => k.Email == model.Email && k.Mat_Khau == model.Password);
                if (customerUser != null)
                {
                    // 1. Tạo Claims cho Khách hàng
                    var claims = new List<Claim>
    {
        new Claim(ClaimTypes.NameIdentifier, customerUser.Ma_Khach_Hang),
        new Claim(ClaimTypes.Name, customerUser.Ho_Va_Ten),
        new Claim(ClaimTypes.Email, customerUser.Email),
        new Claim(ClaimTypes.Role, "Customer") // Gán quyền Customer
    };

                    var identity = new ClaimsIdentity(claims, DefaultAuthenticationTypes.ApplicationCookie);

                    // 2. Đăng nhập bằng OWIN
                    AuthenticationManager.SignOut(DefaultAuthenticationTypes.ApplicationCookie);
                    AuthenticationManager.SignIn(new AuthenticationProperties { IsPersistent = model.RememberMe }, identity);

                    // 3. Lưu Session như cũ
                    Session["CustomerId"] = customerUser.Ma_Khach_Hang;
                    Session["CustomerName"] = customerUser.Ho_Va_Ten;
                    Session["KhachHang"] = customerUser.Ma_Khach_Hang;
                    Session["TenKhachHang"] = customerUser.Ho_Va_Ten;
                    Session["UserType"] = "Customer";

                    if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                    {
                        return Redirect(returnUrl);
                    }
                    return RedirectToAction("Index", "Home");
                }
            }

            ModelState.AddModelError("", "Tên đăng nhập hoặc mật khẩu không chính xác.");
            return View(model);
        }

        //
        // GET: /Account/VerifyCode
        [AllowAnonymous]
        public async Task<ActionResult> VerifyCode(string provider, string returnUrl, bool rememberMe)
        {
            // Require that the user has already logged in via username/password or external login
            if (!await SignInManager.HasBeenVerifiedAsync())
            {
                return View("Error");
            }
            return View(new VerifyCodeViewModel { Provider = provider, ReturnUrl = returnUrl, RememberMe = rememberMe });
        }

        //
        // POST: /Account/VerifyCode
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> VerifyCode(VerifyCodeViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // The following code protects for brute force attacks against the two factor codes. 
            // If a user enters incorrect codes for a specified amount of time then the user account 
            // will be locked out for a specified amount of time. 
            // You can configure the account lockout settings in IdentityConfig
            var result = await SignInManager.TwoFactorSignInAsync(model.Provider, model.Code, isPersistent:  model.RememberMe, rememberBrowser: model.RememberBrowser);
            switch (result)
            {
                case SignInStatus.Success:
                    return RedirectToLocal(model.ReturnUrl);
                case SignInStatus.LockedOut:
                    return View("Lockout");
                case SignInStatus.Failure:
                default:
                    ModelState.AddModelError("", "Invalid code.");
                    return View(model);
            }
        }

        //
        // GET: /Account/Register
        [AllowAnonymous]
        public ActionResult Register()
        {
            return View();
        }

        //
        // POST: /Account/Register
        // POST: /Account/Register
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Register(RegisterViewModel model)
        {
            if (ModelState.IsValid)
            {
                // 1. Vẫn tạo tài khoản Identity (để dự phòng hoặc quản lý bảo mật nếu cần)
                var user = new ApplicationUser { UserName = model.Email, Email = model.Email };
                var result = await UserManager.CreateAsync(user, model.Password);

                if (result.Succeeded)
                {
                    try
                    {
                        using (var db = new WebTMDTEntities1())
                        {
                            string lastMaKH = db.KHACH_HANG
                                                .OrderByDescending(k => k.Ma_Khach_Hang)
                                                .Select(k => k.Ma_Khach_Hang)
                                                .FirstOrDefault();

                            string nextMaKH = AutoGenerateKey.CreateNextCode(lastMaKH, "KH", 7);

                            var newCustomer = new KHACH_HANG
                            {
                                Ma_Khach_Hang = nextMaKH,
                                Ho_Va_Ten = model.HoVaTen,
                                So_Dien_Thoai = model.SoDienThoai,
                                Email = model.Email,
                                Mat_Khau = model.Password
                            };

                            db.KHACH_HANG.Add(newCustomer);
                            await db.SaveChangesAsync();

                            // --- ĐỒNG BỘ ĐĂNG NHẬP THEO CÁCH 1 ---
                            var claims = new List<Claim>
                    {
                        new Claim(ClaimTypes.NameIdentifier, newCustomer.Ma_Khach_Hang), // Lưu mã KH0000x vào Cookie
                        new Claim(ClaimTypes.Name, newCustomer.Ho_Va_Ten),
                        new Claim(ClaimTypes.Email, newCustomer.Email),
                        new Claim(ClaimTypes.Role, "Customer")
                    };
                            var identity = new ClaimsIdentity(claims, DefaultAuthenticationTypes.ApplicationCookie);

                            AuthenticationManager.SignOut(DefaultAuthenticationTypes.ApplicationCookie);
                            AuthenticationManager.SignIn(new AuthenticationProperties { IsPersistent = false }, identity);
                            // ------------------------------------

                            Session["CustomerId"] = newCustomer.Ma_Khach_Hang;
                            Session["CustomerName"] = newCustomer.Ho_Va_Ten;
                            Session["KhachHang"] = newCustomer.Ma_Khach_Hang;
                            Session["TenKhachHang"] = newCustomer.Ho_Va_Ten;
                            Session["UserType"] = "Customer";
                        }
                    }
                    catch (Exception ex)
                    {
                        ModelState.AddModelError("", "Lỗi lưu thông tin khách hàng: " + ex.Message);
                        return View(model);
                    }

                    return RedirectToAction("Index", "Home");
                }
                AddErrors(result);
            }
            return View(model);
        }
        //
        // GET: /Account/ConfirmEmail
        [AllowAnonymous]
        public async Task<ActionResult> ConfirmEmail(string userId, string code)
        {
            if (userId == null || code == null)
            {
                return View("Error");
            }
            var result = await UserManager.ConfirmEmailAsync(userId, code);
            return View(result.Succeeded ? "ConfirmEmail" : "Error");
        }

        //
        // GET: /Account/ForgotPassword
        // GET: /Account/ForgotPassword
        [AllowAnonymous]
        public ActionResult ForgotPassword()
        {
            return View();
        }

        // POST: /Account/ForgotPassword
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> ForgotPassword(ForgotPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            using (var db = new WebTMDTEntities1())
            {
                // 1. Kiểm tra xem Email có tồn tại trong bảng KHACH_HANG của bạn không
                var customer = db.KHACH_HANG.FirstOrDefault(k => k.Email == model.Email);
                if (customer != null)
                {
                    // Tạo mật khẩu mới ngẫu nhiên gồm chữ và số
                    string newPassword = "PS" + new Random().Next(100000, 999999).ToString();

                    // Cập nhật mật khẩu mới (dạng thô) vào bảng KHACH_HANG
                    customer.Mat_Khau = newPassword;
                    await db.SaveChangesAsync();

                    // Cập nhật mật khẩu mã hóa vào Identity (AspNetUsers) để đồng bộ đăng nhập
                    var identityUser = await UserManager.FindByNameAsync(model.Email);
                    if (identityUser != null)
                    {
                        await UserManager.RemovePasswordAsync(identityUser.Id);
                        await UserManager.AddPasswordAsync(identityUser.Id, newPassword);

                        // Tiến hành gọi EmailService để gửi mail thực tế
                        string emailBody = $@"
                    <div style='font-family: Arial, sans-serif; max-width: 500px; margin: 0 auto; padding: 20px; border: 1px solid #ddd; border-radius: 8px;'>
                        <h3 style='color: #007bff; text-align: center;'>MẬT KHẨU MỚI CỦA BẠN</h3>
                        <p>Xin chào <strong>{customer.Ho_Va_Ten}</strong>,</p>
                        <p>Yêu cầu khôi phục mật khẩu tài khoản tại <strong>PHONE STORE</strong> đã thành công.</p>
                        <p>Mật khẩu đăng nhập mới của bạn là:</p>
                        <div style='background-color: #f8f9fa; border: 1px dashed #007bff; padding: 15px; text-align: center; font-size: 1.25rem; font-weight: bold; color: #dc3545;'>
                            {newPassword}
                        </div>
                        <p style='margin-top: 15px;'>Bạn nên đổi lại mật khẩu cá nhân dễ nhớ hơn ngay sau khi đăng nhập thành công để đảm bảo an toàn.</p>
                    </div>";

                        // Gọi SendEmailAsync thực tế từ UserManager (sẽ kích hoạt EmailService bạn đã cấu hình)
                        await UserManager.SendEmailAsync(identityUser.Id, "Mật khẩu mới của bạn - PHONE STORE", emailBody);
                    }

                    return RedirectToAction("ForgotPasswordConfirmation", "Account");
                }

                // 2. Nếu không tìm thấy ở bảng Khách hàng, kiểm tra bảng Admin (QUAN_TRI)
                var admin = db.QUAN_TRI.FirstOrDefault(q => q.Email == model.Email);
                if (admin != null)
                {
                    string newPassword = "Admin" + new Random().Next(100000, 999999).ToString();

                    admin.Mat_Khau = newPassword;
                    await db.SaveChangesAsync();

                    var identityUser = await UserManager.FindByNameAsync(model.Email);
                    if (identityUser != null)
                    {
                        await UserManager.RemovePasswordAsync(identityUser.Id);
                        await UserManager.AddPasswordAsync(identityUser.Id, newPassword);

                        string emailBody = $@"
                    <div style='font-family: Arial, sans-serif; max-width: 500px; margin: 0 auto; padding: 20px; border: 1px solid #ddd; border-radius: 8px;'>
                        <h3 style='color: #007bff; text-align: center;'>MẬT KHẨU QUẢN TRỊ MỚI</h3>
                        <p>Xin chào Admin <strong>{admin.Ho_Va_Ten}</strong>,</p>
                        <p>Mật khẩu quản trị mới của bạn đã được thiết lập lại:</p>
                        <div style='background-color: #f8f9fa; border: 1px dashed #dc3545; padding: 15px; text-align: center; font-size: 1.25rem; font-weight: bold; color: #dc3545;'>
                            {newPassword}
                        </div>
                    </div>";

                        await UserManager.SendEmailAsync(identityUser.Id, "Mật khẩu quản trị mới - PHONE STORE", emailBody);
                    }

                    return RedirectToAction("ForgotPasswordConfirmation", "Account");
                }
            }

            // Nếu không tìm thấy Email ở cả 2 bảng
            ModelState.AddModelError("", "Địa chỉ Email này không tồn tại trên hệ thống.");
            return View(model);
        }
        //
        // GET: /Account/ForgotPasswordConfirmation
        [AllowAnonymous]
        public ActionResult ForgotPasswordConfirmation()
        {
            return View();
        }

        //
        // GET: /Account/ResetPassword
        [AllowAnonymous]
        public ActionResult ResetPassword(string code)
        {
            return code == null ? View("Error") : View();
        }

        //
        // POST: /Account/ResetPassword
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> ResetPassword(ResetPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }
            var user = await UserManager.FindByNameAsync(model.Email);
            if (user == null)
            {
                // Don't reveal that the user does not exist
                return RedirectToAction("ResetPasswordConfirmation", "Account");
            }
            var result = await UserManager.ResetPasswordAsync(user.Id, model.Code, model.Password);
            if (result.Succeeded)
            {
                return RedirectToAction("ResetPasswordConfirmation", "Account");
            }
            AddErrors(result);
            return View();
        }

        //
        // GET: /Account/ResetPasswordConfirmation
        [AllowAnonymous]
        public ActionResult ResetPasswordConfirmation()
        {
            return View();
        }

        //
        // POST: /Account/ExternalLogin
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public ActionResult ExternalLogin(string provider, string returnUrl)
        {
            // Request a redirect to the external login provider
            return new ChallengeResult(provider, Url.Action("ExternalLoginCallback", "Account", new { ReturnUrl = returnUrl }));
        }

        //
        // GET: /Account/SendCode
        [AllowAnonymous]
        public async Task<ActionResult> SendCode(string returnUrl, bool rememberMe)
        {
            var userId = await SignInManager.GetVerifiedUserIdAsync();
            if (userId == null)
            {
                return View("Error");
            }
            var userFactors = await UserManager.GetValidTwoFactorProvidersAsync(userId);
            var factorOptions = userFactors.Select(purpose => new SelectListItem { Text = purpose, Value = purpose }).ToList();
            return View(new SendCodeViewModel { Providers = factorOptions, ReturnUrl = returnUrl, RememberMe = rememberMe });
        }

        //
        // POST: /Account/SendCode
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> SendCode(SendCodeViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View();
            }

            // Generate the token and send it
            if (!await SignInManager.SendTwoFactorCodeAsync(model.SelectedProvider))
            {
                return View("Error");
            }
            return RedirectToAction("VerifyCode", new { Provider = model.SelectedProvider, ReturnUrl = model.ReturnUrl, RememberMe = model.RememberMe });
        }

        //
        // GET: /Account/ExternalLoginCallback
        [AllowAnonymous]
        public async Task<ActionResult> ExternalLoginCallback(string returnUrl)
        {
            var loginInfo = await AuthenticationManager.GetExternalLoginInfoAsync();
            if (loginInfo == null)
            {
                return RedirectToAction("Login");
            }

            // Sign in the user with this external login provider if the user already has a login
            var result = await SignInManager.ExternalSignInAsync(loginInfo, isPersistent: false);
            switch (result)
            {
                case SignInStatus.Success:
                    return RedirectToLocal(returnUrl);
                case SignInStatus.LockedOut:
                    return View("Lockout");
                case SignInStatus.RequiresVerification:
                    return RedirectToAction("SendCode", new { ReturnUrl = returnUrl, RememberMe = false });
                case SignInStatus.Failure:
                default:
                    // If the user does not have an account, then prompt the user to create an account
                    ViewBag.ReturnUrl = returnUrl;
                    ViewBag.LoginProvider = loginInfo.Login.LoginProvider;
                    return View("ExternalLoginConfirmation", new ExternalLoginConfirmationViewModel { Email = loginInfo.Email });
            }
        }

        //
        // POST: /Account/ExternalLoginConfirmation
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> ExternalLoginConfirmation(ExternalLoginConfirmationViewModel model, string returnUrl)
        {
            if (User.Identity.IsAuthenticated)
            {
                return RedirectToAction("Index", "Manage");
            }

            if (ModelState.IsValid)
            {
                // Get the information about the user from the external login provider
                var info = await AuthenticationManager.GetExternalLoginInfoAsync();
                if (info == null)
                {
                    return View("ExternalLoginFailure");
                }
                var user = new ApplicationUser { UserName = model.Email, Email = model.Email };
                var result = await UserManager.CreateAsync(user);
                if (result.Succeeded)
                {
                    result = await UserManager.AddLoginAsync(user.Id, info.Login);
                    if (result.Succeeded)
                    {
                        await SignInManager.SignInAsync(user, isPersistent: false, rememberBrowser: false);
                        return RedirectToLocal(returnUrl);
                    }
                }
                AddErrors(result);
            }

            ViewBag.ReturnUrl = returnUrl;
            return View(model);
        }

        //
        // POST: /Account/LogOff
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult LogOff()
        {
            AuthenticationManager.SignOut(DefaultAuthenticationTypes.ApplicationCookie);

            Session.Clear();
            Session.Abandon();

            return RedirectToAction("Index", "Home");
        }

        //
        // GET: /Account/ExternalLoginFailure
        [AllowAnonymous]
        public ActionResult ExternalLoginFailure()
        {
            return View();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_userManager != null)
                {
                    _userManager.Dispose();
                    _userManager = null;
                }

                if (_signInManager != null)
                {
                    _signInManager.Dispose();
                    _signInManager = null;
                }
            }

            base.Dispose(disposing);
        }

        #region Helpers
        // Used for XSRF protection when adding external logins
        private const string XsrfKey = "XsrfId";

        private IAuthenticationManager AuthenticationManager
        {
            get
            {
                return HttpContext.GetOwinContext().Authentication;
            }
        }

        private void AddErrors(IdentityResult result)
        {
            foreach (var error in result.Errors)
            {
                // Lấy danh sách các lỗi đã được dịch (1 chuỗi lỗi có thể chứa nhiều lỗi con)
                var translatedErrors = TranslateIdentityErrors(error);
                foreach (var msg in translatedErrors)
                {
                    ModelState.AddModelError("", msg);
                }
            }
        }

        private List<string> TranslateIdentityErrors(string rawError)
        {
            var messages = new List<string>();

            // --- 1. KIỂM TRA CÁC LỖI MẬT KHẨU (Có thể xảy ra đồng thời) ---
            if (rawError.Contains("must have at least one non letter or digit"))
                messages.Add("Mật khẩu phải chứa ít nhất một ký tự đặc biệt.");

            if (rawError.Contains("must have at least one uppercase"))
                messages.Add("Mật khẩu phải chứa ít nhất một chữ cái in hoa ('A'-'Z').");

            if (rawError.Contains("must have at least one lowercase"))
                messages.Add("Mật khẩu phải chứa ít nhất một chữ cái thường ('a'-'z').");

            if (rawError.Contains("must have at least one digit"))
                messages.Add("Mật khẩu phải chứa ít nhất một chữ số ('0'-'9').");

            var matchLength = System.Text.RegularExpressions.Regex.Match(rawError, @"Passwords must be at least (\d+) characters");
            if (matchLength.Success)
            {
                messages.Add($"Mật khẩu phải có độ dài tối thiểu {matchLength.Groups[1].Value} ký tự.");
            }

            // Nếu đã tìm thấy các lỗi mật khẩu trên, trả về ngay danh sách các lỗi này
            if (messages.Count > 0)
            {
                return messages;
            }

            // --- 2. CÁC LỖI ĐƠN LẺ KHÁC (Email, Username, Token, Role,...) ---
            if (rawError.Equals("Incorrect password.", StringComparison.OrdinalIgnoreCase))
                messages.Add("Mật khẩu hiện tại không chính xác.");
            else if (rawError.Equals("User already has a password.", StringComparison.OrdinalIgnoreCase))
                messages.Add("Tài khoản người dùng này đã được thiết lập mật khẩu.");
            else if (rawError.Contains("is already taken"))
            {
                if (rawError.ToLower().Contains("email"))
                    messages.Add("Email này đã được sử dụng bởi một tài khoản khác.");
                else
                    messages.Add("Tên đăng nhập này đã tồn tại.");
            }
            else if (rawError.Contains("is invalid, can only contain letters or digits"))
                messages.Add("Tên đăng nhập không hợp lệ, chỉ được phép chứa chữ cái hoặc chữ số.");
            else if (rawError.Contains("is invalid") && rawError.ToLower().Contains("email"))
                messages.Add("Địa chỉ email không đúng định dạng.");
            else if (rawError.Equals("UserId not found.", StringComparison.OrdinalIgnoreCase))
                messages.Add("Không tìm thấy thông tin tài khoản người dùng.");
            else if (rawError.Equals("Invalid token.", StringComparison.OrdinalIgnoreCase))
                messages.Add("Mã xác thực không hợp lệ hoặc đã hết hạn.");
            else if (rawError.Equals("Lockout is not enabled for this user.", StringComparison.OrdinalIgnoreCase))
                messages.Add("Tính năng khóa tài khoản chưa được bật cho người dùng này.");
            else if (rawError.Contains("already exists") && rawError.ToLower().Contains("role"))
                messages.Add("Quyền (Role) này đã tồn tại trong hệ thống.");
            else if (rawError.Contains("does not exist") && rawError.ToLower().Contains("role"))
                messages.Add("Quyền (Role) này không tồn tại trong hệ thống.");
            else if (rawError.Equals("User already in role.", StringComparison.OrdinalIgnoreCase))
                messages.Add("Người dùng đã có quyền này từ trước.");
            else if (rawError.Equals("User is not in role.", StringComparison.OrdinalIgnoreCase))
                messages.Add("Người dùng không thuộc quyền này.");
            else
                messages.Add(rawError); // Lỗi chưa xác định thì giữ nguyên

            return messages;
        }
        private ActionResult RedirectToLocal(string returnUrl)
        {
            if (Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }
            return RedirectToAction("Index", "Home");
        }

        internal class ChallengeResult : HttpUnauthorizedResult
        {
            public ChallengeResult(string provider, string redirectUri)
                : this(provider, redirectUri, null)
            {
            }

            public ChallengeResult(string provider, string redirectUri, string userId)
            {
                LoginProvider = provider;
                RedirectUri = redirectUri;
                UserId = userId;
            }

            public string LoginProvider { get; set; }
            public string RedirectUri { get; set; }
            public string UserId { get; set; }

            public override void ExecuteResult(ControllerContext context)
            {
                var properties = new AuthenticationProperties { RedirectUri = RedirectUri };
                if (UserId != null)
                {
                    properties.Dictionary[XsrfKey] = UserId;
                }
                context.HttpContext.GetOwinContext().Authentication.Challenge(properties, LoginProvider);
            }
        }
        private List<string> GetUserPermissions(string email)
        {
            using (var db = new WebTMDTEntities1()) 
            {
                // 1. Tìm thông tin Admin từ bảng QUAN_TRI dựa vào Email
                var admin = db.QUAN_TRI.FirstOrDefault(q => q.Email == email);
                if (admin == null) return new List<string>();

                // 2. Truy vấn liên kết các bảng: QUAN_TRI_NHOM_QUYEN -> NHOM_QUYEN_CHUC_NANG
                var permissions = admin.NHOM_QUYEN   
                               .SelectMany(nq => nq.CHUC_NANG)  
                               .Select(cn => cn.Ma_Chuc_Nang)    
                               .Distinct()                       
                               .ToList();

                return permissions;
            }
        }
        
        #endregion

    }
}