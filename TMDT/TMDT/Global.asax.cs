using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Web;
using System.Web.Helpers;
using System.Web.Mvc;
using System.Web.Optimization;
using System.Web.Routing;
using TMDT.Models;

namespace TMDT
{
    public class MvcApplication : System.Web.HttpApplication
    {
        private static Timer _orderCleanupTimer;
        protected void Application_Start()
        {
            AntiForgeryConfig.UniqueClaimTypeIdentifier = ClaimTypes.NameIdentifier;
            AreaRegistration.RegisterAllAreas();
            FilterConfig.RegisterGlobalFilters(GlobalFilters.Filters);
            RouteConfig.RegisterRoutes(RouteTable.Routes);
            BundleConfig.RegisterBundles(BundleTable.Bundles);

            _orderCleanupTimer = new Timer(
                ExecuteCancelExpiredOrders,
                null,
                TimeSpan.FromSeconds(10),
                TimeSpan.FromMinutes(5)
            );
        }

        private static void ExecuteCancelExpiredOrders(object state)
        {
            try
            {
                using (var db = new WebTMDTEntities1())
                {
                    db.Database.ExecuteSqlCommand("EXEC sp_AutoCancelExpiredVNPayOrders");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("[loi]: " + ex.Message);
            }
        }

        protected void Application_End()
        {
            _orderCleanupTimer?.Dispose();
        }
    }
}
