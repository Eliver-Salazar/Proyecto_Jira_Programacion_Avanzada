using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Data.SqlClient;
using System.Linq;
using System.Threading.Tasks;
using JiraClone_EF6.Domain.Interfaces;
using JiraClone_EF6.Domain.Models;

namespace JiraClone_EF6.Infrastructure.Repositories
{
    /// <summary>
    /// Lee las tarjetas de un tablero y guarda su posición con EF6.
    /// El contexto pertenece a la solicitud y lo libera Autofac.
    /// </summary>
    public sealed class BoardCardRepository : IBoardCardRepository
    {
        private readonly JiraCloneDBEntities1 _context;

        public BoardCardRepository(JiraCloneDBEntities1 context)
        {
            _context = context
                ?? throw new ArgumentNullException(nameof(context));
        }

        public async Task<List<BoardCardSummary>> GetCardsAsync(
            int projectId, int boardId, int take)
        {
            if (projectId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(projectId));
            }

            if (boardId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(boardId));
            }

            if (take <= 0 || take > 501)
            {
                throw new ArgumentOutOfRangeException(nameof(take));
            }

            // Estados que este tablero reparte entre sus columnas.
            var boardStatusIds = _context.BoardColumnStatuses
                .Where(link => link.BoardId == boardId)
                .Select(link => link.WorkflowStatusId);

            // Siempre se filtra por proyecto: nunca se leen tareas de otro.
            // El orden fijo hace repetible el recorte con Take.
            var issues = await _context.Issues
                .AsNoTracking()
                .Where(issue => issue.ProjectId == projectId
                                && boardStatusIds.Contains(
                                    issue.WorkflowStatusId))
                .OrderBy(issue => issue.IssueNumber)
                .Take(take)
                .Select(issue => new
                {
                    issue.IssueId,
                    issue.IssueNumber,
                    issue.AssigneeUserId,
                    issue.Title,
                    issue.WorkflowStatusId,
                    ProjectKey = issue.Projects.ProjectKey,
                    PriorityName = issue.IssuePriorities.Name
                })
                .ToListAsync();

            var cards = new List<BoardCardSummary>();

            if (issues.Count == 0)
            {
                return cards;
            }

            // Qué columna corresponde a cada estado. La restricción
            // UQ_BoardColumnStatuses_Board_Status garantiza una sola.
            var links = await _context.BoardColumnStatuses
                .AsNoTracking()
                .Where(link => link.BoardId == boardId)
                .Select(link => new
                {
                    link.WorkflowStatusId,
                    link.BoardColumnId
                })
                .ToListAsync();

            var columnByStatus = links.ToDictionary(
                entry => entry.WorkflowStatusId,
                entry => entry.BoardColumnId);

            // Posiciones guardadas. Puede que ninguna tarea tenga todavía.
            var issueIds = issues.Select(entry => entry.IssueId).ToList();

            var placements = await _context.IssueBoardPositions
                .AsNoTracking()
                .Where(place => place.BoardId == boardId
                                && issueIds.Contains(place.IssueId))
                .Select(place => new
                {
                    place.IssueId,
                    place.Position
                })
                .ToListAsync();

            var positionByIssue = placements
                .GroupBy(entry => entry.IssueId)
                .ToDictionary(
                    group => group.Key,
                    group => group.First().Position);

            foreach (var row in issues)
            {
                decimal storedPosition;
                decimal? position = null;

                if (positionByIssue.TryGetValue(row.IssueId, out storedPosition))
                {
                    position = storedPosition;
                }

                cards.Add(new BoardCardSummary
                {
                    IssueId = row.IssueId,
                    BoardColumnId = columnByStatus[row.WorkflowStatusId],
                    IssueNumber = row.IssueNumber,
                    // La clave se arma en memoria; no existe como columna.
                    IssueKey = row.ProjectKey + "-" + row.IssueNumber,
                    Title = row.Title,
                    AssigneeUserId = row.AssigneeUserId,
                    PriorityName = row.PriorityName,
                    Position = position
                });
            }

            return cards;
        }

        public Task LockColumnAsync(int boardColumnId)
        {
            RequirePositive(boardColumnId, nameof(boardColumnId));

            // Un bloqueo fuera de una transacción se soltaría de inmediato.
            if (_context.Database.CurrentTransaction == null)
            {
                throw new InvalidOperationException(
                    "LockColumnAsync debe ejecutarse dentro de una transacción.");
            }

            // UPDLOCK + HOLDLOCK: quien llegue después a la misma columna
            // espera aquí hasta que esta transacción confirme o se deshaga.
            return _context.Database.ExecuteSqlCommandAsync(
                "SELECT BoardColumnId FROM dbo.BoardColumns "
                + "WITH (UPDLOCK, HOLDLOCK) "
                + "WHERE BoardColumnId = @BoardColumnId",
                new SqlParameter("@BoardColumnId", SqlDbType.Int)
                {
                    Value = boardColumnId
                });
        }

        public Task<int> CountCardsInColumnAsync(
            int projectId, int boardId, int boardColumnId)
        {
            RequirePositive(projectId, nameof(projectId));
            RequirePositive(boardId, nameof(boardId));
            RequirePositive(boardColumnId, nameof(boardColumnId));

            var statusIds = ColumnStatusIds(boardId, boardColumnId);

            // Siempre se filtra por proyecto: nunca se cuentan tareas ajenas.
            return _context.Issues.CountAsync(issue =>
                issue.ProjectId == projectId
                && statusIds.Contains(issue.WorkflowStatusId));
        }

        public async Task<decimal> GetNextPositionAsync(
            int projectId, int boardId, int boardColumnId)
        {
            RequirePositive(projectId, nameof(projectId));
            RequirePositive(boardId, nameof(boardId));
            RequirePositive(boardColumnId, nameof(boardColumnId));

            var statusIds = ColumnStatusIds(boardId, boardColumnId);

            // Tareas que hoy están en la columna.
            var issueIds = _context.Issues
                .Where(issue => issue.ProjectId == projectId
                                && statusIds.Contains(issue.WorkflowStatusId))
                .Select(issue => issue.IssueId);

            var highest = await _context.IssueBoardPositions
                .Where(place => place.BoardId == boardId
                                && issueIds.Contains(place.IssueId))
                .Select(place => (decimal?)place.Position)
                .MaxAsync();

            return (highest ?? 0m) + 1m;
        }

        public async Task SetPositionAsync(
            int projectId, int boardId, long issueId, decimal position)
        {
            RequirePositive(projectId, nameof(projectId));
            RequirePositive(boardId, nameof(boardId));

            if (issueId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(issueId));
            }

            if (position < 0m)
            {
                throw new ArgumentOutOfRangeException(nameof(position));
            }

            // Una tarea tiene una sola posición por tablero.
            var existing = await _context.IssueBoardPositions
                .FirstOrDefaultAsync(place => place.ProjectId == projectId
                                              && place.BoardId == boardId
                                              && place.IssueId == issueId);

            if (existing == null)
            {
                // UpdatedAt no la genera SQL en el modelo EF6: se asigna aquí.
                _context.IssueBoardPositions.Add(new IssueBoardPositions
                {
                    ProjectId = projectId,
                    BoardId = boardId,
                    IssueId = issueId,
                    Position = position,
                    UpdatedAt = DateTime.UtcNow
                });
            }
            else
            {
                existing.Position = position;
                existing.UpdatedAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();
        }

        // Estados asignados a una columna del tablero.
        private IQueryable<int> ColumnStatusIds(int boardId, int boardColumnId)
        {
            return _context.BoardColumnStatuses
                .Where(link => link.BoardId == boardId
                               && link.BoardColumnId == boardColumnId)
                .Select(link => link.WorkflowStatusId);
        }

        private static void RequirePositive(int value, string name)
        {
            if (value <= 0)
            {
                throw new ArgumentOutOfRangeException(name);
            }
        }
    }
}