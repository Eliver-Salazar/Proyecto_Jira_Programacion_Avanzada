using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using JiraClone_EF6.Application.DTOs.Boards;
using JiraClone_EF6.Application.Interfaces;
using JiraClone_EF6.Domain.Exceptions;
using JiraClone_EF6.Domain.Interfaces;

namespace JiraClone_EF6.Application.Services
{
    /// <summary>
    /// Arma la vista de un tablero reutilizando los servicios de tableros
    /// y de columnas, que ya comprueban los permisos de lectura.
    /// </summary>
    public sealed class BoardViewService : IBoardViewService
    {
        // Límite de diseño del módulo, no de SQL: mantiene acotada la
        // cantidad de tarjetas que se dibujan en una sola pantalla.
        private const int MaxCards = 200;

        private readonly IBoardService _boardService;
        private readonly IBoardColumnService _columnService;
        private readonly IBoardCardRepository _cardRepository;
        private readonly IProjectAccessService _accessService;

        private readonly IIssueCatalogRepository _catalog;

        public BoardViewService(
            IIssueCatalogRepository catalog,
            IBoardService boardService,
            IBoardColumnService columnService,
            IBoardCardRepository cardRepository,
            IProjectAccessService accessService)
        {
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            _boardService = boardService
                ?? throw new ArgumentNullException(nameof(boardService));
            _columnService = columnService
                ?? throw new ArgumentNullException(nameof(columnService));
            _cardRepository = cardRepository
                ?? throw new ArgumentNullException(nameof(cardRepository));
            _accessService = accessService
                ?? throw new ArgumentNullException(nameof(accessService));
        }

        public async Task<BoardViewDto> GetBoardAsync(
            int projectId, int boardId, string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                throw new UnauthorizedAccessException(
                    "Debe iniciar sesión para acceder a los tableros.");
            }

            if (projectId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(projectId));
            }

            if (boardId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(boardId));
            }

            // Devuelve null si no existe, es de otro proyecto o no hay
            // permiso de lectura; en cualquiera de esos casos no hay vista.
            var board = await _boardService.GetByIdAsync(
                projectId, boardId, userId);

            if (board == null)
            {
                throw new BoardNotFoundException();
            }

            // Vuelve a comprobar el permiso y devuelve solo columnas activas.
            var columns = await _columnService.GetColumnsAsync(
                projectId, boardId, userId);

            // Las tarjetas se leen solo después de superar los permisos.
            // Se pide una más del límite para saber si hay otras.
            var cards = await _cardRepository.GetCardsAsync(
                projectId, boardId, MaxCards + 1);

            var view = new BoardViewDto
            {
                ProjectId = board.ProjectId,
                BoardId = board.BoardId,
                Name = board.Name,
                BoardType = board.BoardType,
                Columns = columns,
                HasMoreCards = cards.Count > MaxCards,

                // Solo controla qué controles se muestran en pantalla.
                CanMove = await _accessService.CanWriteAsync(
                    projectId, userId)
            };

            // Una tarjeta cuya columna esté inactiva no se dibuja.
            var activeColumns = new HashSet<int>(
                columns.Select(column => column.BoardColumnId));

            // Primero las tareas sin posición, por número de tarea; después
            // las que ya se movieron, por posición. Así una tarjeta movida
            // queda al final de su columna, que es donde se coloca.
            var visible = cards
                .Take(MaxCards)
                .Where(item => activeColumns.Contains(item.BoardColumnId))
                .OrderBy(item => item.Position.HasValue ? 1 : 0)
                .ThenBy(item => item.Position)
                .ThenBy(item => item.IssueNumber);

            var names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (cards.Any(c => !string.IsNullOrWhiteSpace(c.AssigneeUserId)))
            {
                foreach (var member in await _catalog.GetMembersAsync(projectId))
                {
                    names[member.UserId] = member.UserName;
                }
            }

            foreach (var card in visible)
            {
                string owner = null;
                if (!string.IsNullOrWhiteSpace(card.AssigneeUserId) &&
                    !names.TryGetValue(card.AssigneeUserId, out owner))
                {
                    owner = "Responsable no disponible";
                }
                view.Cards.Add(new BoardCardDto
                {
                    IssueId = card.IssueId,
                    BoardColumnId = card.BoardColumnId,
                    IssueKey = card.IssueKey,
                    Title = card.Title,
                    AssigneeName = owner,
                    PriorityName = card.PriorityName
                });
            }

            return view;
        }
    }
}