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
    /// Implementa columnas y asociación de estados mediante EF6.
    /// El contexto pertenece a la solicitud y lo libera Autofac.
    /// </summary>
    public sealed class BoardColumnRepository : IBoardColumnRepository
    {
        private readonly JiraCloneDBEntities1 _context;

        public BoardColumnRepository(JiraCloneDBEntities1 context)
        {
            _context = context
                ?? throw new ArgumentNullException(nameof(context));
        }

        public async Task<List<BoardColumnSummary>> GetColumnsAsync(
            int boardId)
        {
            RequirePositive(boardId, nameof(boardId));

            // Lectura sin seguimiento y solo con los campos necesarios.
            var columns = await _context.BoardColumns
                .AsNoTracking()
                .Where(column => column.BoardId == boardId
                                 && column.IsActive)
                .OrderBy(column => column.Position)
                .Select(column => new BoardColumnSummary
                {
                    BoardColumnId = column.BoardColumnId,
                    BoardId = column.BoardId,
                    Name = column.Name,
                    Position = column.Position,
                    WipLimit = column.WipLimit
                })
                .ToListAsync();

            if (columns.Count == 0)
            {
                return columns;
            }

            // Segunda consulta simple para los estados; se reparten en
            // memoria y se evita una proyección anidada más difícil de leer.
            var statuses = await _context.BoardColumnStatuses
                .AsNoTracking()
                .Where(link => link.BoardId == boardId)
                .OrderBy(link => link.WorkflowStatusId)
                .Select(link => new
                {
                    link.BoardColumnId,
                    link.WorkflowStatusId,
                    link.WorkflowStatuses.Name,
                    link.WorkflowStatuses.StatusCategory
                })
                .ToListAsync();

            var byColumn = columns.ToDictionary(column => column.BoardColumnId);

            foreach (var status in statuses)
            {
                BoardColumnSummary target;

                // Ignora estados ligados a columnas inactivas.
                if (byColumn.TryGetValue(status.BoardColumnId, out target))
                {
                    target.Statuses.Add(new BoardStatusItem
                    {
                        WorkflowStatusId = status.WorkflowStatusId,
                        Name = status.Name,
                        Category = status.StatusCategory
                    });
                }
            }

            return columns;
        }

        public Task<List<BoardStatusItem>> GetAvailableStatusesAsync(
            int boardId)
        {
            RequirePositive(boardId, nameof(boardId));

            // Estados que este tablero ya usa en alguna columna.
            var assigned = _context.BoardColumnStatuses
                .Where(link => link.BoardId == boardId)
                .Select(link => link.WorkflowStatusId);

            return _context.WorkflowStatuses
                .AsNoTracking()
                .Where(status => status.IsActive
                                 && !assigned.Contains(
                                     status.WorkflowStatusId))
                .OrderBy(status => status.WorkflowStatusId)
                .Select(status => new BoardStatusItem
                {
                    WorkflowStatusId = status.WorkflowStatusId,
                    Name = status.Name,
                    Category = status.StatusCategory
                })
                .ToListAsync();
        }

        public Task<int> CountColumnsAsync(int boardId)
        {
            RequirePositive(boardId, nameof(boardId));

            return _context.BoardColumns.CountAsync(column =>
                column.BoardId == boardId && column.IsActive);
        }

        public Task<bool> ColumnNameExistsAsync(int boardId, string name)
        {
            RequirePositive(boardId, nameof(boardId));

            // Incluye inactivas: UQ_BoardColumns_Board_Name las cuenta.
            return _context.BoardColumns.AnyAsync(column =>
                column.BoardId == boardId && column.Name == name);
        }

        public Task<bool> ColumnExistsAsync(int boardId, int boardColumnId)
        {
            RequirePositive(boardId, nameof(boardId));
            RequirePositive(boardColumnId, nameof(boardColumnId));

            return _context.BoardColumns.AnyAsync(column =>
                column.BoardId == boardId
                && column.BoardColumnId == boardColumnId
                && column.IsActive);
        }

        public async Task<int> CreateColumnAsync(CreateBoardColumnData data)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            // La nueva columna va al final. El máximo incluye columnas
            // inactivas porque UQ_BoardColumns_Board_Position las cuenta.
            var maxPosition = await _context.BoardColumns
                .Where(column => column.BoardId == data.BoardId)
                .Select(column => (int?)column.Position)
                .MaxAsync();

            var newColumn = new BoardColumns
            {
                BoardId = data.BoardId,
                Name = data.Name,
                Position = (maxPosition ?? 0) + 1,
                WipLimit = data.WipLimit,
                IsActive = true
            };

            try
            {
                // Es una sola fila: SaveChangesAsync ya es atómico por sí mismo.
                _context.BoardColumns.Add(newColumn);
                await _context.SaveChangesAsync();
                return newColumn.BoardColumnId;
            }
            catch (DbUpdateException exception)
            {
                // Evita que la fila fallida quede pendiente en el contexto.
                _context.Entry(newColumn).State = EntityState.Detached;

                if (ViolatesConstraint(
                        exception, "UQ_BoardColumns_Board_Name"))
                {
                    throw new DuplicateBoardColumnNameException(exception);
                }

                // Dos administradores crearon una columna a la vez.
                if (ViolatesConstraint(
                        exception, "UQ_BoardColumns_Board_Position"))
                {
                    throw new BoardColumnConflictException(
                        "Otro usuario modificó las columnas al mismo "
                        + "tiempo. Inténtelo nuevamente.",
                        exception);
                }

                // Otros errores conservan su información para diagnóstico.
                throw;
            }
        }


        public async Task<bool> UpdateColumnAsync(
            int boardId,
            int boardColumnId,
            string name,
            int? wipLimit)
        {
            RequirePositive(boardId, nameof(boardId));
            RequirePositive(boardColumnId, nameof(boardColumnId));

            // Buscar una columna activa del tablero indicado.
            var column = await _context.BoardColumns
                .FirstOrDefaultAsync(c =>
                    c.BoardId == boardId &&
                    c.BoardColumnId == boardColumnId &&
                    c.IsActive);

            if (column == null)
            {
                return false;
            }

            // Verificar nombres duplicados, excluyendo
            // la columna que estamos editando.
            var duplicateName = await _context.BoardColumns
                .AnyAsync(c =>
                    c.BoardId == boardId &&
                    c.BoardColumnId != boardColumnId &&
                    c.Name == name);

            if (duplicateName)
            {
                throw new DuplicateBoardColumnNameException();
            }

            column.Name = name;
            column.WipLimit = wipLimit;

            try
            {
                await _context.SaveChangesAsync();
                return true;
            }
            catch (DbUpdateException exception)
            {
                _context.Entry(column).State = EntityState.Detached;

                if (ViolatesConstraint(
                    exception, "UQ_BoardColumns_Board_Name"))
                {
                    throw new DuplicateBoardColumnNameException(exception);
                }

                throw;
            }
        }


        public async Task<bool> DeleteColumnAsync(
            int boardId,
            int boardColumnId)
        {
            RequirePositive(boardId, nameof(boardId));
            RequirePositive(boardColumnId, nameof(boardColumnId));

            using (var transaction = _context.Database.BeginTransaction(
                System.Data.IsolationLevel.Serializable))
            {
                // Buscar la columna activa.
                var column = await _context.BoardColumns
                    .FirstOrDefaultAsync(c =>
                        c.BoardId == boardId &&
                        c.BoardColumnId == boardColumnId &&
                        c.IsActive);

                if (column == null)
                {
                    return false;
                }

                // Obtener el proyecto al que pertenece el tablero.
                var projectId = await _context.Boards
                    .Where(b => b.BoardId == boardId)
                    .Select(b => b.ProjectId)
                    .SingleAsync();

                // Obtener las asociaciones de estados.
                var links = await _context.BoardColumnStatuses
                    .Where(s =>
                        s.BoardId == boardId &&
                        s.BoardColumnId == boardColumnId)
                    .ToListAsync();

                var statusIds = links
                    .Select(s => s.WorkflowStatusId)
                    .ToList();

                // Verificar si existen tareas en la columna.
                var hasIssues = await _context.Issues
                    .AnyAsync(i =>
                        i.ProjectId == projectId &&
                        statusIds.Contains(i.WorkflowStatusId));

                if (hasIssues)
                {
                    throw new InvalidOperationException(
                        "No se puede eliminar una columna que contiene tareas.");
                }

                // Liberar los estados asociados.
                _context.BoardColumnStatuses.RemoveRange(links);

                // Eliminación lógica de la columna.
                column.IsActive = false;

                await _context.SaveChangesAsync();

                transaction.Commit();

                return true;
            }
        }


        public async Task<bool> MoveColumnAsync(
            int boardId,
            int boardColumnId,
            bool moveUp)
        {
            RequirePositive(boardId, nameof(boardId));
            RequirePositive(boardColumnId, nameof(boardColumnId));

            using (var transaction = _context.Database.BeginTransaction(
                System.Data.IsolationLevel.Serializable))
            {
                // Obtener todas las columnas del tablero.
                var allColumns = await _context.BoardColumns
                    .Where(c => c.BoardId == boardId)
                    .OrderBy(c => c.Position)
                    .ToListAsync();

                // Obtener únicamente las columnas activas.
                var activeColumns = allColumns
                    .Where(c => c.IsActive)
                    .ToList();

                // Buscar la columna que se desea mover.
                var currentIndex = activeColumns.FindIndex(
                    c => c.BoardColumnId == boardColumnId);

                if (currentIndex < 0)
                {
                    return false;
                }

                // Determinar la dirección del movimiento.
                var targetIndex = moveUp
                    ? currentIndex - 1
                    : currentIndex + 1;

                // Validar los límites del tablero.
                if (targetIndex < 0 ||
                    targetIndex >= activeColumns.Count)
                {
                    return false;
                }

                var currentColumn = activeColumns[currentIndex];
                var targetColumn = activeColumns[targetIndex];

                var currentPosition = currentColumn.Position;
                var targetPosition = targetColumn.Position;

                // Calcular una posición temporal libre.
                var temporaryPosition = checked(
                    allColumns.Max(c => c.Position) + 1);

                // Liberar la posición original.
                currentColumn.Position = temporaryPosition;
                await _context.SaveChangesAsync();

                // Mover la columna vecina.
                targetColumn.Position = currentPosition;
                await _context.SaveChangesAsync();

                // Establecer la posición definitiva.
                currentColumn.Position = targetPosition;
                await _context.SaveChangesAsync();

                transaction.Commit();

                return true;
            }
        }


        public async Task AssignStatusAsync(
            int boardId, int boardColumnId, int workflowStatusId)
        {
            RequirePositive(boardId, nameof(boardId));
            RequirePositive(boardColumnId, nameof(boardColumnId));
            RequirePositive(workflowStatusId, nameof(workflowStatusId));

            var link = new BoardColumnStatuses
            {
                BoardId = boardId,
                BoardColumnId = boardColumnId,
                WorkflowStatusId = workflowStatusId
            };

            try
            {
                _context.BoardColumnStatuses.Add(link);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException exception)
            {
                _context.Entry(link).State = EntityState.Detached;

                // Otro administrador asignó el mismo estado primero.
                if (ViolatesConstraint(
                        exception, "UQ_BoardColumnStatuses_Board_Status"))
                {
                    throw new BoardColumnConflictException(
                        "El estado ya está asignado a una columna "
                        + "de este tablero.",
                        exception);
                }

                throw;
            }
        }

        public async Task<bool> RemoveStatusAsync(
            int boardId, int boardColumnId, int workflowStatusId)
        {
            RequirePositive(boardId, nameof(boardId));
            RequirePositive(boardColumnId, nameof(boardColumnId));
            RequirePositive(workflowStatusId, nameof(workflowStatusId));

            // Se filtra por tablero, columna y estado a la vez: nunca se
            // quita una asociación de otro tablero.
            var link = await _context.BoardColumnStatuses
                .FirstOrDefaultAsync(item => item.BoardId == boardId
                                             && item.BoardColumnId == boardColumnId
                                             && item.WorkflowStatusId == workflowStatusId);

            if (link == null)
            {
                return false;
            }

            try
            {
                // Es una sola fila: SaveChangesAsync ya es atómico por sí mismo.
                _context.BoardColumnStatuses.Remove(link);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (DbUpdateException)
            {
                // Evita que la eliminación fallida quede pendiente en el
                // contexto; el error técnico se conserva para diagnóstico.
                _context.Entry(link).State = EntityState.Unchanged;
                throw;
            }
        }

        private static void RequirePositive(int value, string name)
        {
            if (value <= 0)
            {
                throw new ArgumentOutOfRangeException(name);
            }
        }

        private static bool ViolatesConstraint(
            Exception exception, string constraintName)
        {
            // Solo transforma el conflicto de la restricción indicada.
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
                            constraintName,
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
