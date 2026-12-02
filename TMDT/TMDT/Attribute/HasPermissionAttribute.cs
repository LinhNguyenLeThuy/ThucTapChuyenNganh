using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace TMDT.Attribute
{
    public class HasPermissionAttribute : AuthorizeAttribute
    {
        private readonly string _permission;

        public HasPermissionAttribute(string permission)
        {
            _permission = permission;
        }

        // Ghi đè phương thức kiểm tra quyền truy cập
        protected override bool AuthorizeCore(HttpContextBase httpContext)
        {
            // 1. Kiểm tra xem người dùng đã đăng nhập chưa
            if (!httpContext.User.Identity.IsAuthenticated)
            {
                return false;
            }

            // 2. Lấy danh sách mã chức năng lưu trong Session["UserPermissions"]
            var permissions = httpContext.Session["UserPermissions"] as List<string>;

            if (permissions == null)
            {
                return false;
            }

            // 3. Kiểm tra xem danh sách quyền của User này có chứa chức năng yêu cầu không
            return permissions.Contains(_permission);
        }

        // Xử lý khi không có quyền truy cập
        protected override void HandleUnauthorizedRequest(AuthorizationContext filterContext)
        {
            var httpContext = filterContext.HttpContext;

            // THƯỜNG GẶP 1: Chưa đăng nhập hệ thống -> Chuyển hướng về trang Login
            if (!httpContext.User.Identity.IsAuthenticated)
            {
                string currentUrl = httpContext.Request.RawUrl;
                filterContext.Result = new RedirectResult($"/Account/Login?returnUrl={HttpUtility.UrlEncode(currentUrl)}");
                return;
            }

            // THƯỜNG GẶP 2: Đã đăng nhập nhưng không có quyền -> Hiển thị thông báo ngắn gọn
            string message = "Bạn không được cấp quyền sử dụng chức năng này, hãy liên hệ lại với Admin.";

            // Kiểm tra xem yêu cầu gửi đến có phải là AJAX request không (ví dụ: bấm nút xóa bằng Ajax)
            if (httpContext.Request.IsAjaxRequest())
            {
                // Trả về JSON để hiển thị popup thông báo (như SweetAlert hoặc alert) dưới Client
                filterContext.Result = new JsonResult
                {
                    Data = new { success = false, message = message },
                    JsonRequestBehavior = JsonRequestBehavior.AllowGet
                };
                httpContext.Response.StatusCode = 403; // Trả về HTTP Forbidden
            }
            else
            {
                // Trả về nội dung HTML ngắn gọn trực tiếp trên trình duyệt thay vì chuyển hướng trang
                filterContext.Result = new ContentResult
                {
                    Content = $"<div style='padding: 20px; margin: 50px auto; max-width: 600px; border: 1px solid #f5c6cb; background-color: #f8d7da; color: #721c24; border-radius: 8px; font-family: sans-serif; text-align: center;'>" +
                              $"<h4 style='margin-top: 0; font-weight: bold;'>Cảnh báo quyền hạn</h4>" +
                              $"<p>{message}</p>" +
                              $"<a href='javascript:history.back()' style='color: #155724; font-weight: bold; text-decoration: underline;'>Quay lại trang trước</a>" +
                              $"</div>",
                    ContentType = "text/html"
                };
                httpContext.Response.StatusCode = 403;
            }
        }
    }
}