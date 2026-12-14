using System;
using System.Text;
using System.Web;
using System.Web.Mvc;
using System.Web.Optimization;
using System.Web.Routing;

namespace JiraClone_EF6.Web
{
    /// <summary>
    /// Configura la aplicación al iniciarse.
    /// </summary>
    public class MvcApplication : HttpApplication
    {
        protected void Application_Start()
        {
            // Registra las dependencias de los controladores y repositorios.
            DependencyConfig.RegisterDependencies();

            // Registra las áreas funcionales.
            AreaRegistration.RegisterAllAreas();

            // Configura filtros, rutas y recursos de la interfaz.
            FilterConfig.RegisterGlobalFilters(GlobalFilters.Filters);
            RouteConfig.RegisterRoutes(RouteTable.Routes);
            BundleConfig.RegisterBundles(BundleTable.Bundles);
        }

        // Respaldo para excepciones que llegan a ASP.NET sin respuesta de MVC.
        protected void Application_Error(object sender, EventArgs e)
        {
            var error = Server.GetLastError();
            if (error == null || Response.HeadersWritten)
                return;

            var httpError = error as HttpException;
            int code = httpError == null ? 500 : httpError.GetHttpCode();
            if (code != 404 && code != 500)
                return;

            if (code == 500)
                System.Diagnostics.Trace.TraceError("Error no controlado en JiraClone: {0}", error);

            string title = code == 404 ? "Página no disponible" : "No pudimos completar la solicitud";
            string message = code == 404
                ? "Revisá el enlace o buscá el proyecto desde tu espacio de trabajo."
                : "Si estabas guardando cambios, revisá el resultado antes de volver a intentarlo.";

            Response.Clear();
            Response.StatusCode = code;
            Response.TrySkipIisCustomErrors = true;
            Response.Cache.SetNoStore();
            Response.ContentEncoding = Encoding.UTF8;

            bool json = Request.Headers["X-Requested-With"] == "XMLHttpRequest"
                || (Request.Headers["Accept"] ?? "").StartsWith("application/json",
                    StringComparison.OrdinalIgnoreCase);
            Response.ContentType = json ? "application/json" : "text/html";

            if (!string.Equals(Request.HttpMethod, "HEAD", StringComparison.OrdinalIgnoreCase))
            {
                if (json)
                {
                    Response.Write("{\"status\":" + code + ",\"message\":"
                        + HttpUtility.JavaScriptStringEncode(title, true) + "}");
                }
                else
                {
                    // No depende de Razor, de consultas SQL ni del layout.
                    var home = HttpUtility.HtmlAttributeEncode(VirtualPathUtility.ToAbsolute("~/"));
                    var projects = HttpUtility.HtmlAttributeEncode(VirtualPathUtility.ToAbsolute("~/Projects"));
                    Response.Write(@"<!doctype html><html lang='es'><head><meta charset='utf-8'>
<meta name='viewport' content='width=device-width, initial-scale=1'>
<title>" + title + @" · JiraClone</title>
<style>
body{margin:0;background:#f2f5fb;color:#172b4d;font:1rem/1.55 system-ui,sans-serif}
header{padding:1rem 5%;background:#172b4d;color:white;font-weight:700}
main{max-width:34rem;margin:10vh auto;background:white;padding:clamp(1.25rem,5vw,3rem);
border:1px solid #dfe5ef;border-radius:16px}
h1{font-size:1.65rem;line-height:1.25}small{color:#52637d}
nav{display:flex;gap:.8rem;flex-wrap:wrap;margin-top:1.6rem}
a{color:#075fc8;padding:.6rem 1rem;border-radius:7px}
a:first-child{background:#075fc8;color:white;text-decoration:none}
</style></head><body><header>JiraClone</header><main><small>HTTP " + code
                        + "</small><h1>" + title + "</h1><p>" + message
                        + "</p><nav><a href='" + projects + "'>Ir a mis proyectos</a><a href='"
                        + home + "'>Volver al inicio</a></nav></main></body></html>");
                }
            }

            Server.ClearError();
            CompleteRequest();
        }
    }
}
