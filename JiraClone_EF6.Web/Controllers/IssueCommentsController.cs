using System;
using JiraClone_EF6.Application.Services;
using System.Linq;
using System.Data.Entity;
using System.Web;
using System.Threading.Tasks;
using System.Web.Mvc;
using Microsoft.AspNet.Identity;
using Microsoft.AspNet.Identity.Owin;
using JiraClone_EF6.Application.Interfaces;
using JiraClone_EF6.Web.ViewModels.Comments;

namespace JiraClone_EF6.Web.Controllers
{
    [Authorize]
    public sealed class IssueCommentsController : Controller
    {
        private readonly IIssueCommentService _comments;
        private readonly IProjectAccessService _access;

        private readonly CollaborationService _collaboration;

        public IssueCommentsController(
            IIssueCommentService comments,
            IProjectAccessService access, CollaborationService collaboration)
        {
            _collaboration = collaboration ?? throw new ArgumentNullException(nameof(collaboration));
            _comments = comments ?? throw new ArgumentNullException(nameof(comments));
            _access = access ?? throw new ArgumentNullException(nameof(access));
        }

        [HttpGet]
        public async Task<ActionResult> Index(
            int projectId, long issueId, int page = 1)
        {
            var userId = User.Identity.GetUserId();

            try
            {
                var result = await _comments.GetByIssueAsync(
                    projectId, issueId, userId, page, 10);

                var model = new IssueCommentsViewModel
                {
                    ProjectId = projectId,
                    IssueId = issueId,
                    Page = result.Page,
                    HasNextPage = result.HasNextPage,
                    Comments = result.Items,
                    CanWrite = await _access.CanWriteAsync(projectId, userId)
                };

                // Obtener los usuarios que publicaron comentarios.
                var userIds = model.Comments
                    .Select(x => x.AuthorUserId)
                    .Where(x => !string.IsNullOrEmpty(x))
                    .Distinct()
                    .ToList();

                var userManager = HttpContext.GetOwinContext()
                    .GetUserManager<ApplicationUserManager>();

                // Consultar el nombre de usuario registrado en Identity.
                var users = await userManager.Users
                    .Where(x => userIds.Contains(x.Id))
                    .ToDictionaryAsync(x => x.Id, x => x.UserName);

                ViewBag.UserNames = users;
                ViewBag.Actor = userId;
                ViewBag.CanManage = await _access.CanManageAsync(projectId, userId);
                if (page > 1 && !model.Comments.Any())
                    return RedirectToAction("Index", new { projectId, issueId, page = 1 });

                return View(model);
            }
            catch (UnauthorizedAccessException)
            {
                return new HttpStatusCodeResult(403);
            }
            catch (ArgumentException)
            {
                return HttpNotFound();
            }
            catch (OverflowException)
            {
                return new HttpStatusCodeResult(400);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Change(int projectId, long issueId, long commentId,
            string version, string content, int page = 1, bool remove = false)
        {
            if (!ModelState.IsValid || projectId <= 0 || issueId <= 0 || commentId <= 0 || page < 1)
                return new HttpStatusCodeResult(400);

            try
            {
                await _collaboration.Comment(projectId, issueId, User.Identity.GetUserId(),
                    commentId, content, version, remove);
                TempData["CommentSuccess"] = remove ? "Comentario eliminado." : "Comentario actualizado.";
            }
            catch (UnauthorizedAccessException)
            {
                return new HttpStatusCodeResult(403);
            }
            catch (ArgumentException ex)
            {
                TempData["CommentError"] = ex.Message;
            }
            return RedirectToAction("Index", new { projectId, issueId, page });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Add(IssueCommentsViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["CommentError"] =
                    "Escriba un comentario válido (máximo 10000 caracteres).";

                return RedirectToAction("Index", new
                {
                    projectId = model.ProjectId,
                    issueId = model.IssueId
                });
            }

            try
            {
                await _comments.AddAsync(
                    model.ProjectId,
                    model.IssueId,
                    model.Content,
                    User.Identity.GetUserId());

                return RedirectToAction("Index", new
                {
                    projectId = model.ProjectId,
                    issueId = model.IssueId
                });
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
    }
}