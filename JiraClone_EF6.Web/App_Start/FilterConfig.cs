using System.Web.Mvc;
using JiraClone_EF6.Web.Filters;

namespace JiraClone_EF6.Web
{
    public class FilterConfig
    {
        public static void RegisterGlobalFilters(GlobalFilterCollection filters)
        {
            filters.Add(new HandleErrorAttribute());
            filters.Add(new NoStoreAuthenticatedAttribute());
            filters.Add(new FriendlyStatusFilter());
        }

        private sealed class FriendlyStatusFilter : ActionFilterAttribute
        {
            public override void OnActionExecuted(ActionExecutedContext context)
            {
                if (context.IsChildAction || context.Exception != null)
                    return;

                // HttpNotFoundResult también hereda de HttpStatusCodeResult.
                var result = context.Result as HttpStatusCodeResult;
                if (result == null || (result.StatusCode != 403 && result.StatusCode != 404))
                    return;

                var request = context.HttpContext.Request;
                var response = context.HttpContext.Response;
                response.StatusCode = result.StatusCode;
                response.TrySkipIisCustomErrors = true;
                response.Cache.SetNoStore();

                // Mantener la respuesta de estado para clientes que no solicitan una página.
                if (request.IsAjaxRequest() || request.HttpMethod == "HEAD")
                    return;

                // Sustituir el resultado antes de que MVC inicie su ejecución.
                response.ContentType = "text/html";
                context.Result = new ViewResult
                {
                    ViewName = "~/Views/Shared/HttpStatus.cshtml",
                    ViewData = new ViewDataDictionary((object)result.StatusCode)
                };
            }
        }
    }
}
