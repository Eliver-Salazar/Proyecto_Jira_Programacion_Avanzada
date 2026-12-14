using System;
using System.Collections.Generic;
using System.Linq;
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
    /// Visualización del tablero y movimiento de tarjetas.
    /// Las reglas de negocio y autorización se gestionan
    /// en los servicios de Application.
    /// </summary>
    [Authorize]
    public sealed class BoardViewController : Controller
    {
        private readonly IBoardViewService _viewService;
        private readonly IBoardCardService _cardService;

        public BoardViewController(
            IBoardViewService viewService,
            IBoardCardService cardService)
        {
            _viewService = viewService
                ?? throw new ArgumentNullException(nameof(viewService));

            _cardService = cardService
                ?? throw new ArgumentNullException(nameof(cardService));
        }

        // GET /BoardView?projectId=1&boardId=2
        [HttpGet]
        public async Task<ActionResult> Index(
            int? projectId, int? boardId)
        {
            if (!projectId.HasValue || projectId.Value <= 0
                || !boardId.HasValue || boardId.Value <= 0)
            {
                return HttpNotFound();
            }

            var userId = User.Identity.GetUserId();

            try
            {
                var board = await _viewService.GetBoardAsync(
                    projectId.Value, boardId.Value, userId);

                return View(ToViewModel(board));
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

        // POST /BoardView/MoveCard
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> MoveCard(
            MoveBoardCardRequest request)
        {
            if (request == null || !ModelState.IsValid)
            {
                return MoveError(
                    400, "Los datos del movimiento no son válidos.");
            }

            var userId = User.Identity.GetUserId();

            try
            {
                await _cardService.MoveCardAsync(request, userId);

                return Json(new
                {
                    success = true,
                    message = "Tarjeta movida correctamente."
                });
            }
            catch (UnauthorizedAccessException)
            {
                return MoveError(
                    403, "No tiene permiso para mover tarjetas.");
            }
            catch (BoardNotFoundException)
            {
                return MoveError(
                    404, "El tablero no está disponible.");
            }
            catch (IssueNotFoundException)
            {
                return MoveError(
                    404, "La tarea no está disponible.");
            }
            catch (BoardWipLimitException ex)
            {
                return MoveError(409, ex.Message);
            }
            catch (IssueRuleException ex)
            {
                return MoveError(409, ex.Message);
            }
            catch (ArgumentException ex)
            {
                return MoveError(400, ex.Message);
            }
        }

        private JsonResult MoveError(
            int statusCode, string message)
        {
            Response.StatusCode = statusCode;
            Response.TrySkipIisCustomErrors = true;

            return Json(new
            {
                success = false,
                message = message
            });
        }

        private static BoardViewViewModel ToViewModel(
            BoardViewDto board)
        {
            var cardsByColumn = board.Cards
                .GroupBy(card => card.BoardColumnId)
                .ToDictionary(
                    group => group.Key,
                    group => group.ToList());

            return new BoardViewViewModel
            {
                ProjectId = board.ProjectId,
                BoardId = board.BoardId,
                Name = board.Name,
                BoardType = board.BoardType,
                HasMoreCards = board.HasMoreCards,
                CanMove = board.CanMove,
                Columns = board.Columns
                    .Select(column => ToColumn(
                        column, cardsByColumn))
                    .ToList()
            };
        }

        private static BoardViewColumnViewModel ToColumn(
            BoardColumnDto source,
            Dictionary<int, List<BoardCardDto>> cardsByColumn)
        {
            List<BoardCardDto> cards;

            if (!cardsByColumn.TryGetValue(
                source.BoardColumnId, out cards))
            {
                cards = new List<BoardCardDto>();
            }

            return new BoardViewColumnViewModel
            {
                BoardColumnId = source.BoardColumnId,
                Name = source.Name,
                WipLimit = source.WipLimit,
                Cards = cards
                    .Select(item => new BoardCardViewModel
                    {
                        IssueId = item.IssueId,
                        IssueKey = item.IssueKey,
                        Title = item.Title,
                        AssigneeName = item.AssigneeName,
                        PriorityName = item.PriorityName
                    })
                    .ToList()
            };
        }
    }
}