using System;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using System.Web.Mvc;
using Microsoft.AspNet.Identity;
using JiraClone_EF6.Application.DTOs.Boards;
using JiraClone_EF6.Application.Interfaces;
using JiraClone_EF6.Domain.Exceptions;
using JiraClone_EF6.Web.ViewModels.Boards;

namespace JiraClone_EF6.Web.Controllers
{
    /// <summary>
    /// Expone las pantallas del módulo de tableros para usuarios autenticados.
    /// La autorización real vive en BoardService; aquí solo se adaptan
    /// las respuestas HTTP.
    /// </summary>
    [Authorize]
    public sealed class BoardsController : Controller
    {
        private const int PageSize = 20;

        private readonly IBoardService _boardService;
        private readonly IProjectAccessService _accessService;

        public BoardsController(
            IBoardService boardService,
            IProjectAccessService accessService)
        {
            _boardService = boardService
                ?? throw new ArgumentNullException(nameof(boardService));
            _accessService = accessService
                ?? throw new ArgumentNullException(nameof(accessService));
        }

        // GET /Boards?projectId=1&page=1
        [HttpGet]
        public async Task<ActionResult> Index(int? projectId, int page = 1)
        {
            if (!projectId.HasValue
                || projectId.Value <= 0
                || page < 1
                || page > 100000)
            {
                return HttpNotFound();
            }

            // El usuario siempre se obtiene de Identity, nunca del navegador.
            var userId = User.Identity.GetUserId();

            try
            {
                var result = await _boardService.GetByProjectAsync(
                    projectId.Value, userId, page, PageSize);

                return View(new BoardIndexViewModel
                {
                    ProjectId = projectId.Value,
                    Page = result.Page,
                    HasNextPage = result.HasNextPage,
                    // Solo para mostrar u ocultar el botón.
                    CanCreate = await _accessService.CanManageAsync(
                        projectId.Value, userId),
                    Boards = result.Items.Select(ToItem).ToList()
                });
            }
            catch (UnauthorizedAccessException)
            {
                // Misma respuesta que un proyecto inexistente.
                return HttpNotFound();
            }
        }

        // GET /Boards/Details?projectId=1&id=3
        [HttpGet]
        public async Task<ActionResult> Details(int? projectId, int? id)
        {
            if (!projectId.HasValue || projectId.Value <= 0
                || !id.HasValue || id.Value <= 0)
            {
                return HttpNotFound();
            }

            var board = await _boardService.GetByIdAsync(
                projectId.Value, id.Value, User.Identity.GetUserId());

            // Inexistente, de otro proyecto o sin acceso: misma respuesta.
            if (board == null)
            {
                return HttpNotFound();
            }

            return View(ToItem(board));
        }

        // GET /Boards/Create?projectId=1
        [HttpGet]
        public async Task<ActionResult> Create(int? projectId)
        {
            if (!projectId.HasValue || projectId.Value <= 0)
            {
                return HttpNotFound();
            }

            var denied = await CheckCanManageAsync(
                projectId.Value, User.Identity.GetUserId());

            if (denied != null)
            {
                return denied;
            }

            return View(new BoardCreateViewModel { ProjectId = projectId.Value });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Create(BoardCreateViewModel model)
        {
            if (model == null || model.ProjectId <= 0)
            {
                return HttpNotFound();
            }

            var userId = User.Identity.GetUserId();

            // Se comprueba el permiso antes de procesar el formulario.
            var denied = await CheckCanManageAsync(model.ProjectId, userId);

            if (denied != null)
            {
                return denied;
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                var boardId = await _boardService.CreateAsync(
                    new CreateBoardRequest
                    {
                        ProjectId = model.ProjectId,
                        Name = model.Name,
                        Description = model.Description,
                        BoardType = model.BoardType
                    },
                    userId);

                // Evita repetir el POST al actualizar el navegador.
                TempData["Success"] = "Tablero creado correctamente.";

                return RedirectToAction("Details",
                    new { projectId = model.ProjectId, id = boardId });
            }
            catch (DuplicateBoardNameException)
            {
                ModelState.AddModelError(
                    nameof(model.Name),
                    "Ya existe un tablero con ese nombre en este proyecto.");
            }
            catch (UnauthorizedAccessException)
            {
                return new HttpStatusCodeResult(HttpStatusCode.Forbidden);
            }
            catch (ArgumentException exception)
            {
                // Muestra las validaciones controladas de Application.
                ModelState.AddModelError("", exception.Message);
            }
            catch (Exception exception)
            {
                // Registra el diagnóstico sin mostrar detalles técnicos.
                Trace.TraceError("Error al crear tablero: {0}", exception);

                ModelState.AddModelError("",
                    "No se pudo crear el tablero. Inténtelo nuevamente.");
            }

            return View(model);
        }

        // Devuelve null si el usuario puede administrar el proyecto.
        // Si puede verlo pero no administrarlo, responde 403.
        // Si ni siquiera puede verlo, responde 404 para no revelar su existencia.
        private async Task<ActionResult> CheckCanManageAsync(
            int projectId, string userId)
        {
            if (await _accessService.CanManageAsync(projectId, userId))
            {
                return null;
            }

            if (await _accessService.CanViewAsync(projectId, userId))
            {
                return new HttpStatusCodeResult(HttpStatusCode.Forbidden);
            }

            return HttpNotFound();
        }

        private static BoardItemViewModel ToItem(BoardSummaryDto board)
        {
            return new BoardItemViewModel
            {
                BoardId = board.BoardId,
                ProjectId = board.ProjectId,
                Name = board.Name,
                BoardType = board.BoardType
            };
        }
    }
}