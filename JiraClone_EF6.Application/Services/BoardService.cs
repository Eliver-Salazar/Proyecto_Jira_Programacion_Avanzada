using System;
using System.Linq;
using System.Threading.Tasks;
using JiraClone_EF6.Application.DTOs.Boards;
using JiraClone_EF6.Application.DTOs.Common;
using JiraClone_EF6.Application.Interfaces;
using JiraClone_EF6.Domain.Exceptions;
using JiraClone_EF6.Domain.Interfaces;
using JiraClone_EF6.Domain.Models;

namespace JiraClone_EF6.Application.Services
{
    /// <summary>
    /// Coordina permisos, validaciones y operaciones de tableros.
    /// Consultar requiere CanViewAsync; crear requiere CanManageAsync.
    /// </summary>
    public sealed class BoardService : IBoardService
    {
        // Longitudes definidas en dbo.Boards (script 09).
        private const int MaxNameLength = 150;
        private const int MaxDescriptionLength = 500;

        private const int MaxPage = 100000;
        private const int MaxPageSize = 100;

        // Valores permitidos por CK_Boards_Type. SQL sigue siendo la
        // garantía final; esta lista solo da un mensaje claro al usuario.
        private static readonly string[] AllowedBoardTypes =
            { "KANBAN", "SCRUM" };

        private readonly IBoardRepository _boardRepository;
        private readonly IProjectAccessService _accessService;

        public BoardService(
            IBoardRepository boardRepository,
            IProjectAccessService accessService)
        {
            _boardRepository = boardRepository
                ?? throw new ArgumentNullException(nameof(boardRepository));
            _accessService = accessService
                ?? throw new ArgumentNullException(nameof(accessService));
        }

        public async Task<PagedResult<BoardSummaryDto>> GetByProjectAsync(
            int projectId,
            string userId,
            int page,
            int pageSize)
        {
            ValidateUser(userId);

            if (projectId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(projectId));
            }

            if (page < 1 || page > MaxPage)
            {
                throw new ArgumentOutOfRangeException(nameof(page));
            }

            if (pageSize < 1 || pageSize > MaxPageSize)
            {
                throw new ArgumentOutOfRangeException(nameof(pageSize));
            }

            // Un listado sin permiso es un error, no una lista vacía.
            if (!await _accessService.CanViewAsync(projectId, userId))
            {
                throw new UnauthorizedAccessException(
                    "No tiene acceso a los tableros de este proyecto.");
            }

            // Se pide un registro adicional para saber si existe otra página.
            var boards = await _boardRepository.GetByProjectAsync(
                projectId, (page - 1) * pageSize, pageSize + 1);

            var result = new PagedResult<BoardSummaryDto>
            {
                Page = page,
                PageSize = pageSize,
                HasNextPage = boards.Count > pageSize
            };

            foreach (var board in boards.Take(pageSize))
            {
                result.Items.Add(ToDto(board));
            }

            return result;
        }

        public async Task<BoardSummaryDto> GetByIdAsync(
            int projectId,
            int boardId,
            string userId)
        {
            // Según el contrato, una consulta individual devuelve null
            // si no existe, no pertenece al proyecto o no hay permiso.
            if (projectId <= 0
                || boardId <= 0
                || string.IsNullOrWhiteSpace(userId))
            {
                return null;
            }

            if (!await _accessService.CanViewAsync(projectId, userId))
            {
                return null;
            }

            var board = await _boardRepository.GetByIdAsync(
                projectId, boardId);

            return board == null ? null : ToDto(board);
        }

        public async Task<int> CreateAsync(
            CreateBoardRequest request,
            string userId)
        {
            ValidateUser(userId);

            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            if (request.ProjectId <= 0)
            {
                throw new ArgumentException("El proyecto es obligatorio.");
            }

            // Primero el permiso: quien no puede administrar no recibe
            // mensajes de validación sobre un proyecto que no le corresponde.
            if (!await _accessService.CanManageAsync(
                    request.ProjectId, userId))
            {
                throw new UnauthorizedAccessException(
                    "No tiene permiso para crear tableros en este proyecto.");
            }

            // Normaliza los datos antes de validarlos y guardarlos.
            var name = (request.Name ?? "").Trim();
            var description = string.IsNullOrWhiteSpace(request.Description)
                ? null
                : request.Description.Trim();
            var boardType = (request.BoardType ?? "")
                .Trim()
                .ToUpperInvariant();

            if (name.Length == 0 || name.Length > MaxNameLength)
            {
                throw new ArgumentException(
                    "El nombre es obligatorio y admite hasta "
                    + MaxNameLength + " caracteres.");
            }

            if (description != null
                && description.Length > MaxDescriptionLength)
            {
                throw new ArgumentException(
                    "La descripción admite hasta "
                    + MaxDescriptionLength + " caracteres.");
            }

            if (!AllowedBoardTypes.Contains(boardType))
            {
                throw new ArgumentException(
                    "El tipo de tablero debe ser KANBAN o SCRUM.");
            }

            // Mejora el mensaje al usuario; SQL sigue garantizando unicidad.
            if (await _boardRepository.NameExistsAsync(
                    request.ProjectId, name))
            {
                throw new DuplicateBoardNameException();
            }

            return await _boardRepository.CreateAsync(new CreateBoardData
            {
                ProjectId = request.ProjectId,
                Name = name,
                Description = description,
                BoardType = boardType
            });
        }

        private static BoardSummaryDto ToDto(BoardSummary board)
        {
            // Convierte el modelo de Domain en el DTO público del contrato.
            return new BoardSummaryDto
            {
                BoardId = board.BoardId,
                ProjectId = board.ProjectId,
                Name = board.Name,
                BoardType = board.BoardType
            };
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