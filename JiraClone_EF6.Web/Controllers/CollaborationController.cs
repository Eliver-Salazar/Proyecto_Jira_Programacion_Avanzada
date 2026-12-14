using System;
using System.Threading.Tasks;
using System.Web.Mvc;
using Microsoft.AspNet.Identity;
using JiraClone_EF6.Application.Services;
using System.Linq;
using System.Data.Entity;
using System.Web;
using Microsoft.AspNet.Identity.Owin;
namespace JiraClone_EF6.Web.Controllers
{
    [Authorize]
    public sealed class CollaborationController : Controller
    {
        private readonly CollaborationService service;
        public CollaborationController(CollaborationService service) { this.service = service; }
        private string Actor { get { return User.Identity.GetUserId(); } }
        [HttpGet]
        public async Task<ActionResult> Index(int projectId, long issueId, int page = 1)
        {
            try
            {
                ViewBag.ProjectId = projectId;
                ViewBag.IssueId = issueId;
                ViewBag.Page = page;
                ViewBag.Actor = Actor;

                var model = await service.Read(projectId, issueId, Actor, page);

                var userIds = model.Comments.Select(x => x.UserId)
                    .Concat(model.Watchers.Select(x => x.UserId))
                    .Concat(model.WorkLogs.Select(x => x.UserId))
                    .Concat(model.Attachments.Select(x => x.UserId))
                    .Where(x => !string.IsNullOrEmpty(x))
                    .Distinct()
                    .ToList();

                var userManager = HttpContext.GetOwinContext()
                    .GetUserManager<ApplicationUserManager>();

                var users = await userManager.Users
                    .Where(x => userIds.Contains(x.Id))
                    .ToDictionaryAsync(x => x.Id, x => x.UserName);

                ViewBag.UserNames = users;

                return View(model);
            }
            catch (UnauthorizedAccessException)
            {
                return new HttpStatusCodeResult(403);
            }
            catch (ArgumentException)
            {
                return new HttpStatusCodeResult(400);
            }
        }
        private async Task<ActionResult> Change(int p, long i, Func<Task> action)
        {
            if (!ModelState.IsValid) return new HttpStatusCodeResult(400);
            try { await action(); }
            catch (UnauthorizedAccessException) { return new HttpStatusCodeResult(403); }
            catch (ArgumentException ex) { TempData["CollaborationError"] = ex.Message; }
            return RedirectToAction("Index", new { projectId = p, issueId = i });
        }
        [HttpPost, ValidateAntiForgeryToken]
        public Task<ActionResult> Comment(int projectId, long issueId, long id, string content, string version, bool remove = false)
        { return Change(projectId, issueId, () => service.Comment(projectId, issueId, Actor, id, content, version, remove)); }
        [HttpPost, ValidateAntiForgeryToken]
        public Task<ActionResult> Label(int projectId, long issueId, string name)
        { return Change(projectId, issueId, () => service.Label(projectId, issueId, Actor, name)); }
        [HttpPost, ValidateAntiForgeryToken]
        public Task<ActionResult> Assign(int projectId, long issueId, int id, bool remove = false)
        { return Change(projectId, issueId, () => service.Assign(projectId, issueId, Actor, id, remove)); }
        [HttpPost, ValidateAntiForgeryToken]
        public Task<ActionResult> Follow(int projectId, long issueId, bool remove = false)
        { return Change(projectId, issueId, () => service.Follow(projectId, issueId, Actor, remove)); }
        [HttpPost, ValidateAntiForgeryToken]
        public Task<ActionResult> Log(int projectId, long issueId, int minutes, string content, DateTime date)
        { return Change(projectId, issueId, () => service.Log(projectId, issueId, Actor, minutes, content, date)); }
        [HttpGet]
        [OutputCache(NoStore = true, Duration = 0, VaryByParam = "*")]
        public async Task<ActionResult> UnreadCount()
        {
            return Json(new { count = await service.UnreadCountAsync(Actor) }, JsonRequestBehavior.AllowGet);
        }

        [HttpGet]
        public async Task<ActionResult> Notifications(int page = 1)
        {
            if (page < 1 || page > 100000) return HttpNotFound();
            var items = await service.Notifications(Actor, page);
            if (page > 1 && items.Count == 0) return RedirectToAction("Notifications");
            ViewBag.Page = page;
            ViewBag.HasNext = items.Count > 20;
            return View(items.Take(20).ToList());
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<ActionResult> MarkRead(long id, int page = 1)
        {
            try
            {
                await service.MarkRead(Actor, id);
                TempData["NoticeRead"] = "Notificación marcada como leída.";
                return RedirectToAction("Notifications", new { page });
            }
            catch (ArgumentException) { return HttpNotFound(); }
        }
    }
}