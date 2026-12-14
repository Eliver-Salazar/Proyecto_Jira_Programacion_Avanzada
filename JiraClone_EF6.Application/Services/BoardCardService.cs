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
    /// Mueve tarjetas entre columnas. El cambio de estado lo hace siempre
    /// IIssueWorkflowService (módulo de tareas): aquí no se actualiza
    /// WorkflowStatusId ni se duplican las reglas de transición.
    /// </summary>
    public sealed class BoardCardService : IBoardCardService
    {
        private readonly IProjectAccessService _accessService;
        private readonly IBoardRepository _boardRepository;
        private readonly IBoardColumnRepository _columnRepository;
        private readonly IBoardCardRepository _cardRepository;
        private readonly IIssueReadService _issueReadService;
        private readonly IIssueWorkflowService _workflowService;
        private readonly IBoardTransactionFactory _transactionFactory;

        public BoardCardService(
            IProjectAccessService accessService,
            IBoardRepository boardRepository,
            IBoardColumnRepository columnRepository,
            IBoardCardRepository cardRepository,
            IIssueReadService issueReadService,
            IIssueWorkflowService workflowService,
            IBoardTransactionFactory transactionFactory)
        {
            _accessService = accessService
                ?? throw new ArgumentNullException(nameof(accessService));
            _boardRepository = boardRepository
                ?? throw new ArgumentNullException(nameof(boardRepository));
            _columnRepository = columnRepository
                ?? throw new ArgumentNullException(nameof(columnRepository));
            _cardRepository = cardRepository
                ?? throw new ArgumentNullException(nameof(cardRepository));
            _issueReadService = issueReadService
                ?? throw new ArgumentNullException(nameof(issueReadService));
            _workflowService = workflowService
                ?? throw new ArgumentNullException(nameof(workflowService));
            _transactionFactory = transactionFactory
                ?? throw new ArgumentNullException(nameof(transactionFactory));
        }

        public async Task MoveCardAsync(
            MoveBoardCardRequest request, string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                throw new UnauthorizedAccessException(
                    "Debe iniciar sesión para mover tarjetas.");
            }

            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            if (request.ProjectId <= 0
                || request.BoardId <= 0
                || request.IssueId <= 0
                || request.TargetBoardColumnId <= 0)
            {
                throw new ArgumentException(
                    "Los datos del movimiento no son válidos.");
            }

            // Mover una tarjeta cambia el estado de la tarea, así que exige
            // el mismo permiso que el módulo de tareas: MEMBER o ADMIN.
            if (!await _accessService.CanWriteAsync(
                    request.ProjectId, userId))
            {
                throw new UnauthorizedAccessException(
                    "No tiene permiso para mover tarjetas en este proyecto.");
            }

            // Devuelve null si no existe, está inactivo o es de otro proyecto.
            if (await _boardRepository.GetByIdAsync(
                    request.ProjectId, request.BoardId) == null)
            {
                throw new BoardNotFoundException();
            }

            var columns = await _columnRepository.GetColumnsAsync(
                request.BoardId);

            var target = columns.FirstOrDefault(column =>
                column.BoardColumnId == request.TargetBoardColumnId);

            if (target == null)
            {
                throw new ArgumentException(
                    "La columna de destino no existe en este tablero.");
            }

            // Devuelve null si la tarea no existe o es de otro proyecto. Trae
            // también las transiciones permitidas desde su estado actual,
            // calculadas por el módulo de tareas.
            var issue = await _issueReadService.GetDetailsAsync(
                request.ProjectId, request.IssueId, userId);

            if (issue == null)
            {
                throw new IssueNotFoundException();
            }

            // La columna de origen se deduce del estado actual de la tarea.
            var source = columns.FirstOrDefault(column =>
                column.Statuses.Any(status =>
                    status.WorkflowStatusId == issue.WorkflowStatusId));

            if (source == null)
            {
                throw new ArgumentException(
                    "La tarea no aparece en este tablero porque su estado "
                    + "no está asignado a ninguna columna.");
            }

            var sameColumn = source.BoardColumnId == target.BoardColumnId;
            var targetStatusId = 0;

            if (!sameColumn)
            {
                // Una columna puede agrupar varios estados: se elige el
                // primero que sea una transición permitida desde el actual.
                var allowed = new HashSet<int>(
                    issue.AvailableTransitions.Select(
                        transition => transition.Id));

                var chosen = target.Statuses.FirstOrDefault(status =>
                    allowed.Contains(status.WorkflowStatusId));

                if (chosen == null)
                {
                    throw new IssueRuleException(
                        "No hay una transición permitida desde el estado "
                        + "actual hacia esa columna.");
                }

                targetStatusId = chosen.WorkflowStatusId;
            }

            // Límite, posición, cambio de estado y registro de la posición
            // se confirman juntos o no se confirma nada.
            using (var transaction = _transactionFactory.Begin())
            {
                // Los movimientos simultáneos hacia esta columna se ponen
                // en fila para que el conteo del WIP sea fiable.
                await _cardRepository.LockColumnAsync(target.BoardColumnId);

                if (!sameColumn && target.WipLimit.HasValue)
                {
                    var count = await _cardRepository.CountCardsInColumnAsync(
                        request.ProjectId,
                        request.BoardId,
                        target.BoardColumnId);

                    if (count >= target.WipLimit.Value)
                    {
                        throw new BoardWipLimitException(
                            target.Name, target.WipLimit.Value);
                    }
                }

                // Se calcula antes del cambio, para que la tarea que se
                // mueve no cuente como parte de la columna de destino.
                var position = await _cardRepository.GetNextPositionAsync(
                    request.ProjectId,
                    request.BoardId,
                    target.BoardColumnId);

                if (!sameColumn)
                {
                    await _workflowService.ChangeStatusAsync(
                        request.ProjectId,
                        request.IssueId,
                        targetStatusId,
                        userId);
                }

                await _cardRepository.SetPositionAsync(
                    request.ProjectId,
                    request.BoardId,
                    request.IssueId,
                    position);

                transaction.Commit();
            }
        }
    }
}
