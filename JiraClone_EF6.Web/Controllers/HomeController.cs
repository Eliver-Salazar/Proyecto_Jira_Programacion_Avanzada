using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using Microsoft.AspNet.Identity;
using System.Threading.Tasks;
using JiraClone_EF6.Application.Services;

namespace JiraClone_EF6.Web.Controllers
{
    public class HomeController : Controller
    {
        private readonly IDashboardService _dashboard;
        public HomeController(IDashboardService dashboard) { _dashboard = dashboard; }

        [OutputCache(NoStore = true, Duration = 0, VaryByParam = "*")]
        public async Task<ActionResult> Index()
        {
            if (!Request.IsAuthenticated) return View();
            var userId = User.Identity.GetUserId();
            if (string.IsNullOrWhiteSpace(userId)) return new HttpUnauthorizedResult();
            return View("Dashboard", await _dashboard.GetAsync(userId));
        }

        public ActionResult About()
        {
            ViewBag.Message = "Your application description page.";

            return View();
        }

        public ActionResult Contact()
        {
            ViewBag.Message = "Your contact page.";

            return View();
        }
    }
}