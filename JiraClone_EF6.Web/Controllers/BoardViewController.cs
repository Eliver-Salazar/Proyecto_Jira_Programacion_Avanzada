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
    /// Pantalla de solo lectura de un tablero con sus columnas y tarjetas.
    /// La autorización real vive en BoardViewService; aquí solo se
    /// adaptan las respuestas HTTP.
    /// </summary>
    [Authorize]
    public sealed class BoardViewController : Controller
    {
        private readonly IBoardViewService _viewService;

        public BoardViewController(IBoardViewService viewService)
        {
            _viewService = viewService
                ?? throw new ArgumentNullException(nameof(viewService));
        }

        // GET /BoardView?projectId=1&boardId=2
        [HttpGet]
        public async Task<ActionResult> Index(int? projectId, int? boardId)
        {
            if (!projectId.HasValue || projectId.Value <= 0
                || !boardId.HasValue || boardId.Value <= 0)
            {
                return HttpNotFound();
            }

            // El usuario siempre se obtiene de Identity, nunca del navegador.
            var userId = User.Identity.GetUserId();

            try
            {
                var board = await _viewService.GetBoardAsync(
                    projectId.Value, boardId.Value, userId);

                return View(ToViewModel(board));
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

        private static BoardViewViewModel ToViewModel(BoardViewDto board)
        {
            // Agrupa las tarjetas por columna conservando su orden.
            var cardsByColumn = board.Cards
                .GroupBy(card => card.BoardColumnId)
                .ToDictionary(group => group.Key, group => group.ToList());

            return new BoardViewViewModel
            {
                ProjectId = board.ProjectId,
                BoardId = board.BoardId,
                Name = board.Name,
                BoardType = board.BoardType,
                HasMoreCards = board.HasMoreCards,
                Columns = board.Columns
                    .Select(column => ToColumn(column, cardsByColumn))
                    .ToList()
            };
        }

        private static BoardViewColumnViewModel ToColumn(
            BoardColumnDto source,
            Dictionary<int, List<BoardCardDto>> cardsByColumn)
        {
            List<BoardCardDto> cards;

            // Una columna sin tarjetas no aparece en el diccionario.
            if (!cardsByColumn.TryGetValue(source.BoardColumnId, out cards))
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
                        PriorityName = item.PriorityName
                    })
                    .ToList()
            };
        }
    }
}
