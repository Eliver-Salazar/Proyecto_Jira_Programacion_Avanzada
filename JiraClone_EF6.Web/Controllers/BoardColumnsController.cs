using System;
using System.Collections.Generic;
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
    /// Pantallas de configuración de columnas y estados de un tablero.
    /// La autorización real vive en BoardColumnService; aquí solo se
    /// adaptan las respuestas HTTP.
    /// </summary>
    [Authorize]
    public sealed class BoardColumnsController : Controller
    {
        private readonly IBoardColumnService _columnService;
        private readonly IProjectAccessService _accessService;

        public BoardColumnsController(
            IBoardColumnService columnService,
            IProjectAccessService accessService)
        {
            _columnService = columnService
                ?? throw new ArgumentNullException(nameof(columnService));
            _accessService = accessService
                ?? throw new ArgumentNullException(nameof(accessService));
        }

        // GET /BoardColumns?projectId=1&boardId=2
        [HttpGet]
        public async Task<ActionResult> Index(int? projectId, int? boardId)
        {
            if (!IsValid(projectId) || !IsValid(boardId))
            {
                return HttpNotFound();
            }

            // El usuario siempre se obtiene de Identity, nunca del navegador.
            var userId = User.Identity.GetUserId();

            try
            {
                var columns = await _columnService.GetColumnsAsync(
                    projectId.Value, boardId.Value, userId);

                var canManage = await _accessService.CanManageAsync(
                    projectId.Value, userId);

                // Los estados disponibles solo se consultan a quien configura.
                var available = canManage
                    ? await _columnService.GetAvailableStatusesAsync(
                        projectId.Value, boardId.Value, userId)
                    : new List<BoardStatusDto>();

                return View(new BoardColumnsIndexViewModel
                {
                    ProjectId = projectId.Value,
                    BoardId = boardId.Value,
                    CanManage = canManage,
                    Columns = columns.Select(ToColumnItem).ToList(),
                    AvailableStatuses = available
                        .Select(status => new SelectListItem
                        {
                            Value = status.WorkflowStatusId.ToString(),
                            Text = status.Name
                        })
                        .ToList()
                });
            }
            catch (UnauthorizedAccessException)
            {
                // Misma respuesta que un proyecto inexistente.
                return HttpNotFound();
            }
            catch (BoardNotFoundException)
            {
                return HttpNotFound();
            }
        }

        // GET /BoardColumns/Create?projectId=1&boardId=2
        [HttpGet]
        public async Task<ActionResult> Create(int? projectId, int? boardId)
        {
            if (!IsValid(projectId) || !IsValid(boardId))
            {
                return HttpNotFound();
            }

            var denied = await CheckCanManageAsync(
                projectId.Value, User.Identity.GetUserId());

            if (denied != null)
            {
                return denied;
            }

            return View(new BoardColumnCreateViewModel
            {
                ProjectId = projectId.Value,
                BoardId = boardId.Value
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Create(BoardColumnCreateViewModel model)
        {
            if (model == null || model.ProjectId <= 0 || model.BoardId <= 0)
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
                await _columnService.CreateColumnAsync(
                    new CreateBoardColumnRequest
                    {
                        ProjectId = model.ProjectId,
                        BoardId = model.BoardId,
                        Name = model.Name,
                        WipLimit = model.WipLimit
                    },
                    userId);

                // Evita repetir el POST al actualizar el navegador.
                TempData["Success"] = "Columna creada correctamente.";

                return RedirectToAction("Index",
                    new { projectId = model.ProjectId, boardId = model.BoardId });
            }
            catch (DuplicateBoardColumnNameException)
            {
                ModelState.AddModelError(
                    nameof(model.Name),
                    "Ya existe una columna con ese nombre en este tablero.");
            }
            catch (BoardNotFoundException)
            {
                return HttpNotFound();
            }
            catch (UnauthorizedAccessException)
            {
                return new HttpStatusCodeResult(HttpStatusCode.Forbidden);
            }
            catch (BoardColumnConflictException exception)
            {
                // Mensaje controlado: por ejemplo, otro usuario editó a la vez.
                ModelState.AddModelError("", exception.Message);
            }
            catch (ArgumentException exception)
            {
                // Muestra las validaciones controladas de Application.
                ModelState.AddModelError("", exception.Message);
            }
            catch (Exception exception)
            {
                // Registra el diagnóstico sin mostrar detalles técnicos.
                Trace.TraceError("Error al crear columna: {0}", exception);

                ModelState.AddModelError("",
                    "No se pudo crear la columna. Inténtelo nuevamente.");
            }

            return View(model);
        }


        [HttpGet]
        public async Task<ActionResult> Edit(
            int? projectId,
            int? boardId,
            int? boardColumnId)
        {
            if (!IsValid(projectId) ||
                !IsValid(boardId) ||
                !IsValid(boardColumnId))
            {
                return HttpNotFound();
            }

            var userId = User.Identity.GetUserId();

            var denied = await CheckCanManageAsync(
                projectId.Value, userId);

            if (denied != null)
            {
                return denied;
            }

            try
            {
                var columns = await _columnService.GetColumnsAsync(
                    projectId.Value,
                    boardId.Value,
                    userId);

                var column = columns.FirstOrDefault(c =>
                    c.BoardColumnId == boardColumnId.Value);

                if (column == null)
                {
                    return HttpNotFound();
                }

                return View(new BoardColumnEditViewModel
                {
                    ProjectId = projectId.Value,
                    BoardId = boardId.Value,
                    BoardColumnId = column.BoardColumnId,
                    Name = column.Name,
                    WipLimit = column.WipLimit
                });
            }
            catch (UnauthorizedAccessException)
            {
                return HttpNotFound();
            }
            catch (BoardNotFoundException)
            {
                return HttpNotFound();
            }
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Edit(
            BoardColumnEditViewModel model)
        {
            if (model == null ||
                model.ProjectId <= 0 ||
                model.BoardId <= 0 ||
                model.BoardColumnId <= 0)
            {
                return HttpNotFound();
            }

            var userId = User.Identity.GetUserId();

            var denied = await CheckCanManageAsync(
                model.ProjectId, userId);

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
                await _columnService.UpdateColumnAsync(
                    new UpdateBoardColumnRequest
                    {
                        ProjectId = model.ProjectId,
                        BoardId = model.BoardId,
                        BoardColumnId = model.BoardColumnId,
                        Name = model.Name,
                        WipLimit = model.WipLimit
                    },
                    userId);

                TempData["Success"] =
                    "Columna actualizada correctamente.";

                return RedirectToAction("Index", new
                {
                    projectId = model.ProjectId,
                    boardId = model.BoardId
                });
            }
            catch (DuplicateBoardColumnNameException)
            {
                ModelState.AddModelError(
                    nameof(model.Name),
                    "Ya existe una columna con ese nombre.");
            }
            catch (BoardNotFoundException)
            {
                return HttpNotFound();
            }
            catch (UnauthorizedAccessException)
            {
                return new HttpStatusCodeResult(
                    HttpStatusCode.Forbidden);
            }
            catch (BoardColumnConflictException exception)
            {
                ModelState.AddModelError("", exception.Message);
            }
            catch (ArgumentException exception)
            {
                ModelState.AddModelError("", exception.Message);
            }
            catch (Exception exception)
            {
                Trace.TraceError(
                    "Error al editar columna: {0}", exception);

                ModelState.AddModelError("",
                    "No se pudo actualizar la columna.");
            }

            return View(model);
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Delete(
            int? projectId,
            int? boardId,
            int? boardColumnId)
        {
            if (!IsValid(projectId) ||
                !IsValid(boardId) ||
                !IsValid(boardColumnId))
            {
                return HttpNotFound();
            }

            var userId = User.Identity.GetUserId();

            var denied = await CheckCanManageAsync(
                projectId.Value, userId);

            if (denied != null)
            {
                return denied;
            }

            try
            {
                await _columnService.DeleteColumnAsync(
                    projectId.Value,
                    boardId.Value,
                    boardColumnId.Value,
                    userId);

                TempData["Success"] =
                    "Columna eliminada correctamente.";
            }
            catch (BoardNotFoundException)
            {
                return HttpNotFound();
            }
            catch (UnauthorizedAccessException)
            {
                return new HttpStatusCodeResult(
                    HttpStatusCode.Forbidden);
            }
            catch (BoardColumnConflictException exception)
            {
                TempData["Error"] = exception.Message;
            }
            catch (ArgumentException exception)
            {
                TempData["Error"] = exception.Message;
            }
            catch (InvalidOperationException exception)
            {
                TempData["Error"] = exception.Message;
            }
            catch (Exception exception)
            {
                Trace.TraceError(
                    "Error al eliminar columna: {0}", exception);

                TempData["Error"] =
                    "No se pudo eliminar la columna.";
            }

            return RedirectToAction("Index", new
            {
                projectId = projectId.Value,
                boardId = boardId.Value
            });
        }



        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Move(
            int? projectId,
            int? boardId,
            int? boardColumnId,
            bool? moveUp)
        {
            if (!IsValid(projectId) ||
                !IsValid(boardId) ||
                !IsValid(boardColumnId) ||
                !moveUp.HasValue)
            {
                return HttpNotFound();
            }

            var userId = User.Identity.GetUserId();

            var denied = await CheckCanManageAsync(
                projectId.Value, userId);

            if (denied != null)
            {
                return denied;
            }

            try
            {
                await _columnService.MoveColumnAsync(
                    projectId.Value,
                    boardId.Value,
                    boardColumnId.Value,
                    moveUp.Value,
                    userId);

                TempData["Success"] =
                    "Columna reordenada correctamente.";
            }
            catch (BoardNotFoundException)
            {
                return HttpNotFound();
            }
            catch (UnauthorizedAccessException)
            {
                return new HttpStatusCodeResult(
                    HttpStatusCode.Forbidden);
            }
            catch (BoardColumnConflictException exception)
            {
                TempData["Error"] = exception.Message;
            }
            catch (ArgumentException exception)
            {
                TempData["Error"] = exception.Message;
            }
            catch (InvalidOperationException exception)
            {
                TempData["Error"] = exception.Message;
            }
            catch (Exception exception)
            {
                Trace.TraceError(
                    "Error al reordenar columna: {0}", exception);

                TempData["Error"] =
                    "No se pudo reordenar la columna.";
            }

            return RedirectToAction("Index", new
            {
                projectId = projectId.Value,
                boardId = boardId.Value
            });
        }




        // POST /BoardColumns/AssignStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> AssignStatus(
            int? projectId,
            int? boardId,
            int? boardColumnId,
            int? workflowStatusId)
        {
            if (!IsValid(projectId) || !IsValid(boardId))
            {
                return HttpNotFound();
            }

            var userId = User.Identity.GetUserId();

            var denied = await CheckCanManageAsync(projectId.Value, userId);

            if (denied != null)
            {
                return denied;
            }

            // Un desplegable sin selección llega como nulo, no como error 500.
            if (!IsValid(boardColumnId) || !IsValid(workflowStatusId))
            {
                TempData["Error"] = "Seleccione un estado para asignar.";

                return RedirectToAction("Index",
                    new { projectId = projectId.Value, boardId = boardId.Value });
            }

            try
            {
                await _columnService.AssignStatusAsync(
                    projectId.Value,
                    boardId.Value,
                    boardColumnId.Value,
                    workflowStatusId.Value,
                    userId);

                TempData["Success"] = "Estado asignado correctamente.";
            }
            catch (BoardNotFoundException)
            {
                return HttpNotFound();
            }
            catch (UnauthorizedAccessException)
            {
                return new HttpStatusCodeResult(HttpStatusCode.Forbidden);
            }
            catch (BoardColumnConflictException exception)
            {
                TempData["Error"] = exception.Message;
            }
            catch (ArgumentException exception)
            {
                TempData["Error"] = exception.Message;
            }
            catch (Exception exception)
            {
                Trace.TraceError("Error al asignar estado: {0}", exception);

                TempData["Error"] =
                    "No se pudo asignar el estado. Inténtelo nuevamente.";
            }

            return RedirectToAction("Index",
                new { projectId = projectId.Value, boardId = boardId.Value });
        }

        // POST /BoardColumns/RemoveStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> RemoveStatus(
            int? projectId,
            int? boardId,
            int? boardColumnId,
            int? workflowStatusId)
        {
            if (!IsValid(projectId) || !IsValid(boardId))
            {
                return HttpNotFound();
            }

            var userId = User.Identity.GetUserId();

            var denied = await CheckCanManageAsync(projectId.Value, userId);

            if (denied != null)
            {
                return denied;
            }

            if (!IsValid(boardColumnId) || !IsValid(workflowStatusId))
            {
                TempData["Error"] = "Seleccione el estado que desea quitar.";

                return RedirectToAction("Index",
                    new { projectId = projectId.Value, boardId = boardId.Value });
            }

            try
            {
                await _columnService.RemoveStatusAsync(
                    projectId.Value,
                    boardId.Value,
                    boardColumnId.Value,
                    workflowStatusId.Value,
                    userId);

                TempData["Success"] = "Estado quitado de la columna.";
            }
            catch (BoardNotFoundException)
            {
                return HttpNotFound();
            }
            catch (UnauthorizedAccessException)
            {
                return new HttpStatusCodeResult(HttpStatusCode.Forbidden);
            }
            catch (ArgumentException exception)
            {
                TempData["Error"] = exception.Message;
            }
            catch (Exception exception)
            {
                Trace.TraceError("Error al quitar estado: {0}", exception);

                TempData["Error"] =
                    "No se pudo quitar el estado. Inténtelo nuevamente.";
            }

            return RedirectToAction("Index",
                new { projectId = projectId.Value, boardId = boardId.Value });
        }

        private static bool IsValid(int? id)
        {
            return id.HasValue && id.Value > 0;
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

        private static BoardColumnItemViewModel ToColumnItem(
            BoardColumnDto source)
        {
            return new BoardColumnItemViewModel
            {
                BoardColumnId = source.BoardColumnId,
                Name = source.Name,
                Position = source.Position,
                WipLimit = source.WipLimit,
                Statuses = source.Statuses
                    .Select(status => new BoardStatusViewModel
                    {
                        WorkflowStatusId = status.WorkflowStatusId,
                        Name = status.Name,
                        Category = status.Category
                    })
                    .ToList()
            };
        }
    }
}
