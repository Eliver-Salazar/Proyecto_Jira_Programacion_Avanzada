using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using JiraClone_EF6.Application.DTOs.Boards;
using JiraClone_EF6.Application.Interfaces;
using JiraClone_EF6.Domain.Exceptions;
using JiraClone_EF6.Domain.Interfaces;
using JiraClone_EF6.Domain.Models;

namespace JiraClone_EF6.Application.Services
{
    /// <summary>
    /// Coordina permisos, validaciones y operaciones de columnas.
    /// Consultar requiere CanViewAsync; configurar requiere CanManageAsync.
    /// </summary>
    public sealed class BoardColumnService : IBoardColumnService
    {
        // Longitud definida en dbo.BoardColumns (script 09).
        private const int MaxNameLength = 100;

        // Límite de diseño del módulo, no de SQL: mantiene acotado el
        // tablero que se dibuja. Es una constante fácil de cambiar.
        private const int MaxColumnsPerBoard = 20;

        private readonly IBoardRepository _boardRepository;
        private readonly IBoardColumnRepository _columnRepository;
        private readonly IProjectAccessService _accessService;

        public BoardColumnService(
            IBoardRepository boardRepository,
            IBoardColumnRepository columnRepository,
            IProjectAccessService accessService)
        {
            _boardRepository = boardRepository
                ?? throw new ArgumentNullException(nameof(boardRepository));
            _columnRepository = columnRepository
                ?? throw new ArgumentNullException(nameof(columnRepository));
            _accessService = accessService
                ?? throw new ArgumentNullException(nameof(accessService));
        }

        public async Task<List<BoardColumnDto>> GetColumnsAsync(
            int projectId, int boardId, string userId)
        {
            ValidateUser(userId);
            ValidateIds(projectId, boardId);

            if (!await _accessService.CanViewAsync(projectId, userId))
            {
                throw new UnauthorizedAccessException(
                    "No tiene acceso a los tableros de este proyecto.");
            }

            await EnsureBoardExistsAsync(projectId, boardId);

            var columns = await _columnRepository.GetColumnsAsync(boardId);

            return columns.Select(ToDto).ToList();
        }

        public async Task<List<BoardStatusDto>> GetAvailableStatusesAsync(
            int projectId, int boardId, string userId)
        {
            ValidateUser(userId);
            ValidateIds(projectId, boardId);
            await EnsureCanManageAsync(projectId, userId);
            await EnsureBoardExistsAsync(projectId, boardId);

            var statuses = await _columnRepository
                .GetAvailableStatusesAsync(boardId);

            return statuses.Select(ToDto).ToList();
        }

        public async Task<int> CreateColumnAsync(
            CreateBoardColumnRequest request, string userId)
        {
            ValidateUser(userId);

            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            ValidateIds(request.ProjectId, request.BoardId);

            // Primero el permiso: quien no puede administrar no recibe
            // mensajes de validación sobre un tablero que no le corresponde.
            await EnsureCanManageAsync(request.ProjectId, userId);
            await EnsureBoardExistsAsync(request.ProjectId, request.BoardId);

            var name = (request.Name ?? "").Trim();

            if (name.Length == 0 || name.Length > MaxNameLength)
            {
                throw new ArgumentException(
                    "El nombre es obligatorio y admite hasta "
                    + MaxNameLength + " caracteres.");
            }

            if (request.WipLimit.HasValue && request.WipLimit.Value < 1)
            {
                throw new ArgumentException(
                    "El límite WIP debe ser mayor que cero.");
            }

            if (await _columnRepository.CountColumnsAsync(request.BoardId)
                >= MaxColumnsPerBoard)
            {
                throw new ArgumentException(
                    "Un tablero admite hasta "
                    + MaxColumnsPerBoard + " columnas.");
            }

            // Mejora el mensaje al usuario; SQL sigue garantizando unicidad.
            if (await _columnRepository.ColumnNameExistsAsync(
                    request.BoardId, name))
            {
                throw new DuplicateBoardColumnNameException();
            }

            return await _columnRepository.CreateColumnAsync(
                new CreateBoardColumnData
                {
                    BoardId = request.BoardId,
                    Name = name,
                    WipLimit = request.WipLimit
                });
        }


        public async Task UpdateColumnAsync(
            UpdateBoardColumnRequest request, string userId)
        {
            ValidateUser(userId);

            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            ValidateIds(request.ProjectId, request.BoardId);

            // Verificar permisos y pertenencia del tablero.
            await EnsureCanManageAsync(request.ProjectId, userId);
            await EnsureBoardExistsAsync(
                request.ProjectId, request.BoardId);

            // Validar el identificador de la columna.
            if (request.BoardColumnId <= 0)
            {
                throw new ArgumentException(
                    "Seleccione una columna válida.");
            }

            // Validar que la columna exista en el tablero.
            if (!await _columnRepository.ColumnExistsAsync(
                request.BoardId, request.BoardColumnId))
            {
                throw new ArgumentException(
                    "La columna no existe en este tablero.");
            }

            // Validar el nombre.
            var name = (request.Name ?? "").Trim();

            if (name.Length == 0 || name.Length > MaxNameLength)
            {
                throw new ArgumentException(
                    "El nombre es obligatorio y admite hasta "
                    + MaxNameLength + " caracteres.");
            }

            // Validar el límite WIP.
            if (request.WipLimit.HasValue &&
                request.WipLimit.Value < 1)
            {
                throw new ArgumentException(
                    "El límite WIP debe ser mayor que cero.");
            }

            // Actualizar la columna.
            var updated = await _columnRepository.UpdateColumnAsync(
                request.BoardId,
                request.BoardColumnId,
                name,
                request.WipLimit);

            if (!updated)
            {
                throw new ArgumentException(
                    "No se pudo actualizar la columna.");
            }
        }


        public async Task DeleteColumnAsync(
            int projectId,
            int boardId,
            int boardColumnId,
            string userId)
        {
            ValidateUser(userId);
            ValidateIds(projectId, boardId);

            // Verificar permisos de administración.
            await EnsureCanManageAsync(projectId, userId);

            // Verificar que el tablero pertenezca al proyecto.
            await EnsureBoardExistsAsync(projectId, boardId);

            // Validar el identificador de la columna.
            if (boardColumnId <= 0)
            {
                throw new ArgumentException(
                    "Seleccione una columna válida.");
            }

            // Verificar que la columna exista y esté activa.
            if (!await _columnRepository.ColumnExistsAsync(
                boardId, boardColumnId))
            {
                throw new ArgumentException(
                    "La columna no existe en este tablero.");
            }

            // Ejecutar la eliminación lógica.
            var deleted = await _columnRepository.DeleteColumnAsync(
                boardId, boardColumnId);

            if (!deleted)
            {
                throw new ArgumentException(
                    "No se pudo eliminar la columna.");
            }
        }


        public async Task MoveColumnAsync(
            int projectId,
            int boardId,
            int boardColumnId,
            bool moveUp,
            string userId)
        {
            ValidateUser(userId);
            ValidateIds(projectId, boardId);

            // Verificar permisos de administración.
            await EnsureCanManageAsync(projectId, userId);

            // Verificar que el tablero pertenezca al proyecto.
            await EnsureBoardExistsAsync(projectId, boardId);

            // Validar el identificador de la columna.
            if (boardColumnId <= 0)
            {
                throw new ArgumentException(
                    "Seleccione una columna válida.");
            }

            // Verificar que la columna exista y esté activa.
            if (!await _columnRepository.ColumnExistsAsync(
                boardId, boardColumnId))
            {
                throw new ArgumentException(
                    "La columna no existe en este tablero.");
            }

            // Ejecutar el movimiento de la columna.
            var moved = await _columnRepository.MoveColumnAsync(
                boardId, boardColumnId, moveUp);

            // Controlar movimientos no permitidos.
            if (!moved)
            {
                throw new InvalidOperationException(
                    "No se puede mover la columna en esa dirección.");
            }
        }




        public async Task AssignStatusAsync(
            int projectId,
            int boardId,
            int boardColumnId,
            int workflowStatusId,
            string userId)
        {
            ValidateUser(userId);
            ValidateIds(projectId, boardId);

            if (boardColumnId <= 0 || workflowStatusId <= 0)
            {
                throw new ArgumentException(
                    "Seleccione una columna y un estado válidos.");
            }

            await EnsureCanManageAsync(projectId, userId);
            await EnsureBoardExistsAsync(projectId, boardId);

            // La columna debe estar activa y pertenecer a este tablero.
            if (!await _columnRepository.ColumnExistsAsync(
                    boardId, boardColumnId))
            {
                throw new ArgumentException(
                    "La columna no existe en este tablero.");
            }

            // Un estado disponible es activo y aún no está en ninguna
            // columna de este tablero, así que una sola consulta cubre
            // "existe", "está activo" y "no está duplicado".
            var available = await _columnRepository
                .GetAvailableStatusesAsync(boardId);

            if (!available.Any(
                    status => status.WorkflowStatusId == workflowStatusId))
            {
                throw new BoardColumnConflictException(
                    "El estado no está disponible: no existe, está inactivo "
                    + "o ya está asignado a otra columna de este tablero.");
            }

            await _columnRepository.AssignStatusAsync(
                boardId, boardColumnId, workflowStatusId);
        }

        public async Task RemoveStatusAsync(
            int projectId,
            int boardId,
            int boardColumnId,
            int workflowStatusId,
            string userId)
        {
            ValidateUser(userId);
            ValidateIds(projectId, boardId);

            if (boardColumnId <= 0 || workflowStatusId <= 0)
            {
                throw new ArgumentException(
                    "Seleccione una columna y un estado válidos.");
            }

            await EnsureCanManageAsync(projectId, userId);
            await EnsureBoardExistsAsync(projectId, boardId);

            // La columna debe estar activa y pertenecer a este tablero.
            if (!await _columnRepository.ColumnExistsAsync(
                    boardId, boardColumnId))
            {
                throw new ArgumentException(
                    "La columna no existe en este tablero.");
            }

            // Solo se quita la asociación; las tareas no se modifican.
            if (!await _columnRepository.RemoveStatusAsync(
                    boardId, boardColumnId, workflowStatusId))
            {
                throw new ArgumentException(
                    "El estado no está asignado a esa columna.");
            }
        }

        private async Task EnsureCanManageAsync(int projectId, string userId)
        {
            if (!await _accessService.CanManageAsync(projectId, userId))
            {
                throw new UnauthorizedAccessException(
                    "No tiene permiso para configurar tableros "
                    + "en este proyecto.");
            }
        }

        private async Task EnsureBoardExistsAsync(int projectId, int boardId)
        {
            // Devuelve null si no existe, está inactivo o es de otro
            // proyecto, así que también valida la pertenencia.
            if (await _boardRepository.GetByIdAsync(projectId, boardId) == null)
            {
                throw new BoardNotFoundException();
            }
        }

        private static BoardColumnDto ToDto(BoardColumnSummary column)
        {
            var dto = new BoardColumnDto
            {
                BoardColumnId = column.BoardColumnId,
                BoardId = column.BoardId,
                Name = column.Name,
                Position = column.Position,
                WipLimit = column.WipLimit
            };

            foreach (var status in column.Statuses)
            {
                dto.Statuses.Add(ToDto(status));
            }

            return dto;
        }

        private static BoardStatusDto ToDto(BoardStatusItem status)
        {
            return new BoardStatusDto
            {
                WorkflowStatusId = status.WorkflowStatusId,
                Name = status.Name,
                Category = status.Category
            };
        }

        private static void ValidateIds(int projectId, int boardId)
        {
            if (projectId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(projectId));
            }

            if (boardId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(boardId));
            }
        }

        private static void ValidateUser(string userId)
        {
            // Toda operación requiere una identidad autenticada.
            if (string.IsNullOrWhiteSpace(userId))
            {
                throw new UnauthorizedAccessException(
                    "Debe iniciar sesión para acceder a los tableros.");
            }
        }
    }
}
