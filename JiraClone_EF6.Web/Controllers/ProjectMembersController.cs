using System;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Web.Mvc;
using Microsoft.AspNet.Identity;
using JiraClone_EF6.Application.Interfaces;
using JiraClone_EF6.Web.ViewModels.Projects;

namespace JiraClone_EF6.Web.Controllers
{
    [Authorize]
    public sealed class ProjectMembersController : Controller
    {
        private readonly IProjectService _projects;
        private readonly IProjectMemberService _members;

        public ProjectMembersController(
            IProjectService projects, IProjectMemberService members)
        {
            _projects = projects ?? throw new ArgumentNullException(nameof(projects));
            _members = members ?? throw new ArgumentNullException(nameof(members));
        }

        [HttpGet]
        public async Task<ActionResult> Index(int? projectId)
        {
            if (projectId.GetValueOrDefault() <= 0)
                return HttpNotFound();

            return await RenderIndexAsync(projectId.Value, null);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<ActionResult> Add(
            int? projectId,
            [Bind(Prefix = "NewMember")] ProjectMembersViewModel.AddProjectMemberInput input)
        {
            if (projectId.GetValueOrDefault() <= 0)
                return HttpNotFound();

            if (input == null)
                ModelState.AddModelError("", "Complete el correo y el rol del integrante.");

            if (!ModelState.IsValid || input == null)
                return await RenderIndexAsync(projectId.Value, input);

            try
            {
                await _members.AddAsync(projectId.Value, input.Email,
                    input.ProjectRole, User.Identity.GetUserId());
                TempData["Success"] = "Se agregó el integrante al proyecto.";
                return RedirectToAction("Index", new { projectId });
            }
            catch (UnauthorizedAccessException)
            {
                return HttpNotFound();
            }
            catch (ArgumentException ex)
            {
                ModelState.AddModelError("", ex.Message);
            }
            catch (Exception ex)
            {
                Trace.TraceError("Error al agregar integrante al proyecto {0}: {1}", projectId, ex);
                ModelState.AddModelError("", "No se pudo agregar el integrante. Revise la lista antes de reintentar.");
            }

            return await RenderIndexAsync(projectId.Value, input);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public Task<ActionResult> UpdateRole(
            int? projectId, int? projectMemberId, string projectRole)
        {
            return ChangeAsync(projectId, projectMemberId,
                (p, m, actor) => _members.UpdateRoleAsync(p, m, projectRole, actor),
                "Rol actualizado correctamente.");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public Task<ActionResult> Remove(int? projectId, int? projectMemberId)
        {
            return ChangeAsync(projectId, projectMemberId,
                (p, m, actor) => _members.RemoveAsync(p, m, actor),
                "Se retiró el integrante del proyecto.");
        }

        private async Task<ActionResult> ChangeAsync(
            int? projectId, int? projectMemberId,
            Func<int, int, string, Task> change, string success)
        {
            if (!ModelState.IsValid || projectId.GetValueOrDefault() <= 0
                || projectMemberId.GetValueOrDefault() <= 0)
                return HttpNotFound();

            try
            {
                await change(projectId.Value, projectMemberId.Value, User.Identity.GetUserId());
                TempData["Success"] = success;
            }
            catch (UnauthorizedAccessException)
            {
                return HttpNotFound();
            }
            catch (ArgumentException ex)
            {
                TempData["Error"] = ex.Message;
            }
            catch (Exception ex)
            {
                Trace.TraceError("Error al modificar la membresía {0} del proyecto {1}: {2}",
                    projectMemberId, projectId, ex);
                TempData["Error"] = "No se pudo actualizar la membresía. Revise la lista antes de reintentar.";
            }

            return RedirectToAction("Index", new { projectId });
        }

        private async Task<ActionResult> RenderIndexAsync(
            int projectId, ProjectMembersViewModel.AddProjectMemberInput input)
        {
            Response.Cache.SetNoStore();
            var actor = User.Identity.GetUserId();
            try
            {
                var project = await _projects.GetByIdAsync(projectId, actor);
                if (project == null)
                    return HttpNotFound();

                // GetByProjectAsync exige administración antes de consultar los correos.
                var model = new ProjectMembersViewModel
                {
                    ProjectId = project.ProjectId,
                    ProjectKey = project.ProjectKey,
                    Name = project.Name,
                    Members = await _members.GetByProjectAsync(projectId, actor)
                };

                if (input != null)
                    model.NewMember = input;

                return View("Index", model);
            }
            catch (UnauthorizedAccessException)
            {
                return HttpNotFound();
            }
            catch (Exception ex)
            {
                Trace.TraceError("Error al consultar integrantes del proyecto {0}: {1}", projectId, ex);
                Response.StatusCode = 500;
                return View("Error");
            }
        }
    }
}
