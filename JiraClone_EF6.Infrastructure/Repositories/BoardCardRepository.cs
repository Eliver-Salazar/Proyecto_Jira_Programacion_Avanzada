using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Threading.Tasks;
using JiraClone_EF6.Domain.Interfaces;
using JiraClone_EF6.Domain.Models;

namespace JiraClone_EF6.Infrastructure.Repositories
{
    /// <summary>
    /// Lee las tarjetas de un tablero con EF6. No modifica datos.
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
                    PriorityName = row.PriorityName,
                    Position = position
                });
            }

            return cards;
        }
    }
}
