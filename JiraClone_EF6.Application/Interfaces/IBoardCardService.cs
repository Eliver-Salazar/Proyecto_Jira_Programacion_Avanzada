using System.Threading.Tasks;
using JiraClone_EF6.Application.DTOs.Boards;

namespace JiraClone_EF6.Application.Interfaces
{
    /// <summary>
    /// Movimiento de tarjetas entre columnas de un tablero.
    /// Contrato propio del módulo de tableros (Darien).
    /// Requiere CanWriteAsync: mover una tarjeta cambia el estado de la tarea.
    /// Excepciones:
    /// - UnauthorizedAccessException: sin sesión o sin permiso de escritura.
    /// - BoardNotFoundException: el tablero no existe en ese proyecto.
    /// - IssueNotFoundException: la tarea no existe en ese proyecto.
    /// - ArgumentException: datos inválidos o la tarea no está en el tablero.
    /// - IssueRuleException: no hay transición permitida hacia esa columna.
    /// - BoardWipLimitException: la columna de destino está llena.
    /// </summary>
    public interface IBoardCardService
    {
        Task MoveCardAsync(MoveBoardCardRequest request, string userId);
    }
}
