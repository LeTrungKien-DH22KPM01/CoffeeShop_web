using System.Web.Mvc;
using System.Web.Routing;

namespace CoffeeShop_web.Filters
{
    public class AdminOnlyAttribute : ActionFilterAttribute
    {
        public override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            var session = filterContext.HttpContext.Session;
            var quyen = (session != null && session["Quyen"] != null) ? session["Quyen"].ToString() : "";

            // Không phải Admin -> đá về Login
            if (quyen != "Admin")
            {
                filterContext.Result = new RedirectToRouteResult(
                    new RouteValueDictionary(new { controller = "Auth", action = "Login" })
                );
                return;
            }

            base.OnActionExecuting(filterContext);
        }
    }
}
