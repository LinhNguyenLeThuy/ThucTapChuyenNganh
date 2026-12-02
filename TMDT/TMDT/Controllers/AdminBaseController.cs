using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;

namespace TMDT.Controllers
{
    public class AdminBaseController : Controller
    {
        protected override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            var httpContext = filterContext.HttpContext;

            // 1. Kiểm tra xem người dùng đã đăng nhập với tư cách là Admin chưa
            // (Đồng bộ với Session["AdminId"] và Session["UserType"] từ hàm Login)
            if (httpContext.Session["AdminId"] == null || httpContext.Session["UserType"]?.ToString() != "Admin")
            {
                // Lấy URL hiện tại mà người dùng đang cố truy cập để làm returnUrl
                string currentUrl = httpContext.Request.RawUrl;

                // Điều hướng sang trang đăng nhập kèm theo tham số returnUrl
                filterContext.Result = new RedirectToRouteResult(
                    new RouteValueDictionary(new
                    {
                        controller = "Account",
                        action = "Login",
                        returnUrl = currentUrl
                    })
                );
            }

            base.OnActionExecuting(filterContext);
        }
    }
}