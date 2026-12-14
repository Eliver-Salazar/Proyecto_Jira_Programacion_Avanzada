using System.Collections.Generic;
using System.Threading.Tasks;
using JiraClone_EF6.Application.DTOs.Boards;

namespace JiraClone_EF6.Application.Interfaces
{
    /// <summary>
    /// Configuración de columnas y asociación de estados de un tablero.
    /// Contrato propio del módulo de tableros (Darien).
    /// Excepciones comunes:
    /// - UnauthorizedAccessException: sin permiso sobre el proyecto.
    /// - BoardNotFoundException: el tablero no existe en ese proyecto.
    /// - ArgumentException: datos inválidos.
    /// </summary>
    public interface IBoardColumnService
    {
        // Requiere CanViewAsync. Columnas activas con sus estados.
        Task<List<BoardColumnDto>> GetColumnsAsync(
            int projectId, int boardId, string userId);

        // Requiere CanManageAsync. Estados que aún no están en ninguna
        // columna del tablero (para el formulario de asociación).
        Task<List<BoardStatusDto>> GetAvailableStatusesAsync(
            int projectId, int boardId, string userId);

        // Requiere CanManageAsync. La columna se agrega al final.
        // Lanza DuplicateBoardColumnNameException si el nombre se repite.
        Task<int> CreateColumnAsync(
            CreateBoardColumnRequest request, string userId);

        // Requiere CanManageAsync.
        // Actualiza el nombre y el límite WIP de una columna.
        Task UpdateColumnAsync(
            UpdateBoardColumnRequest request, string userId);

        // Requiere CanManageAsync.
        // Elimina lógicamente una columna del tablero.
        Task DeleteColumnAsync(
            int projectId,
            int boardId,
            int boardColumnId,
            string userId);

        // Permite cambiar el orden de una columna.
        Task MoveColumnAsync(
            int projectId,
            int boardId,
            int boardColumnId,
            bool moveUp,
            string userId);

        // Requiere CanManageAsync. Un estado solo puede estar en una
        // columna por tablero; si no, lanza BoardColumnConflictException.
        Task AssignStatusAsync(
            int projectId,
            int boardId,
            int boardColumnId,
            int workflowStatusId,
            string userId);

        // Requiere CanManageAsync. Quita un estado de una columna; las
        // tareas con ese estado dejan de mostrarse en el tablero hasta que
        // se asigne a otra columna. No modifica ninguna tarea.
        Task RemoveStatusAsync(
            int projectId,
            int boardId,
            int boardColumnId,
            int workflowStatusId,
            string userId);
    }
}
