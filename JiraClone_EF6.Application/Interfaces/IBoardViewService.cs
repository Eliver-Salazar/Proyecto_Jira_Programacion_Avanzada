using System.Threading.Tasks;
using JiraClone_EF6.Application.DTOs.Boards;

namespace JiraClone_EF6.Application.Interfaces
{
    /// <summary>
    /// Visualización de un tablero con sus columnas y tarjetas.
    /// Contrato propio del módulo de tableros (Darien).
    /// Requiere CanViewAsync sobre el proyecto.
    /// Excepciones:
    /// - UnauthorizedAccessException: no hay sesión o no hay permiso.
    /// - BoardNotFoundException: el tablero no existe en ese proyecto.
    /// </summary>
    public interface IBoardViewService
    {
        Task<BoardViewDto> GetBoardAsync(
            int projectId, int boardId, string userId);
    }
}
