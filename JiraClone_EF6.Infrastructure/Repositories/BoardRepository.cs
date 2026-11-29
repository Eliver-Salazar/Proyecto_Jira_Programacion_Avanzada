using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Data.SqlClient;
using System.Linq;
using System.Threading.Tasks;
using JiraClone_EF6.Domain.Exceptions;
using JiraClone_EF6.Domain.Interfaces;
using JiraClone_EF6.Domain.Models;

namespace JiraClone_EF6.Infrastructure.Repositories
{
    /// <summary>
    /// Implementa las consultas y la creación de tableros mediante EF6.
    /// El contexto pertenece a la solicitud y lo libera Autofac.
    /// </summary>
    public sealed class BoardRepository : IBoardRepository
    {
        private readonly JiraCloneDBEntities1 _context;

        public BoardRepository(JiraCloneDBEntities1 context)
        {
            _context = context
                ?? throw new ArgumentNullException(nameof(context));
        }

        public Task<List<BoardSummary>> GetByProjectAsync(
            int projectId, int skip, int take)
        {
            if (projectId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(projectId));
            }

            if (skip < 0 || take <= 0 || take > 101)
            {
                throw new ArgumentOutOfRangeException(nameof(take));
            }

            // Lectura sin seguimiento: solo se proyectan los campos necesarios.
            // EF6 exige un orden estable para poder paginar con Skip/Take.
            return _context.Boards
                .AsNoTracking()
                .Where(board => board.ProjectId == projectId
                                && board.IsActive)
                .OrderBy(board => board.Name)
                .ThenBy(board => board.BoardId)
                .Skip(skip)
                .Take(take)
                .Select(board => new BoardSummary
                {
                    BoardId = board.BoardId,
                    ProjectId = board.ProjectId,
                    Name = board.Name,
                    BoardType = board.BoardType
                })
                .ToListAsync();
        }

        public Task<BoardSummary> GetByIdAsync(int projectId, int boardId)
        {
            if (projectId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(projectId));
            }

            if (boardId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(boardId));
            }

            // Filtra por proyecto Y tablero: un BoardId de otro proyecto
            // nunca se devuelve aunque el usuario conozca su número.
            return _context.Boards
                .AsNoTracking()
                .Where(board => board.ProjectId == projectId
                                && board.BoardId == boardId
                                && board.IsActive)
                .Select(board => new BoardSummary
                {
                    BoardId = board.BoardId,
                    ProjectId = board.ProjectId,
                    Name = board.Name,
                    BoardType = board.BoardType
                })
                .SingleOrDefaultAsync();
        }

        public Task<bool> NameExistsAsync(int projectId, string name)
        {
            if (projectId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(projectId));
            }

            // Incluye tableros inactivos: UQ_Boards_Project_Name los cuenta.
            return _context.Boards.AnyAsync(board =>
                board.ProjectId == projectId && board.Name == name);
        }

        public async Task<int> CreateAsync(CreateBoardData data)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            // IsActive y CreatedAt no son generadas por SQL en el modelo EF6,
            // por eso se asignan aquí. RowVersion la calcula SQL Server.
            var board = new Boards
            {
                ProjectId = data.ProjectId,
                Name = data.Name,
                Description = data.Description,
                BoardType = data.BoardType,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            try
            {
                // Es una sola fila: SaveChangesAsync ya es atómico por sí mismo.
                _context.Boards.Add(board);
                await _context.SaveChangesAsync();
                return board.BoardId;
            }
            catch (DbUpdateException exception)
            {
                // La restricción SQL resuelve también duplicados concurrentes.
                if (IsDuplicateBoardName(exception))
                {
                    throw new DuplicateBoardNameException(exception);
                }

                // Otros errores conservan su información para diagnóstico.
                throw;
            }
        }

        private static bool IsDuplicateBoardName(Exception exception)
        {
            // Solo transforma el conflicto de esta restricción concreta.
            for (var current = exception;
                 current != null;
                 current = current.InnerException)
            {
                var sqlException = current as SqlException;

                if (sqlException == null)
                {
                    continue;
                }

                foreach (SqlError error in sqlException.Errors)
                {
                    if ((error.Number == 2601 || error.Number == 2627)
                        && error.Message.IndexOf(
                            "UQ_Boards_Project_Name",
                            StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
