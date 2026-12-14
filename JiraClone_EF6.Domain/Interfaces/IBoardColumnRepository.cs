using System.Collections.Generic;
using System.Threading.Tasks;
using JiraClone_EF6.Domain.Models;

namespace JiraClone_EF6.Domain.Interfaces
{
    /// <summary>
    /// Contrato de persistencia de columnas y estados de un tablero.
    /// No verifica permisos ni que el tablero pertenezca al proyecto:
    /// eso corresponde al servicio de Application.
    /// </summary>
    public interface IBoardColumnRepository
    {
        // Columnas activas ordenadas por posición, con sus estados.
        Task<List<BoardColumnSummary>> GetColumnsAsync(int boardId);

        // Estados activos que todavía no están en ninguna columna del tablero.
        Task<List<BoardStatusItem>> GetAvailableStatusesAsync(int boardId);

        // Cantidad de columnas activas del tablero.
        Task<int> CountColumnsAsync(int boardId);

        // Incluye columnas inactivas: la restricción SQL también las cuenta.
        Task<bool> ColumnNameExistsAsync(int boardId, string name);

        // Verdadero si la columna está activa y pertenece al tablero.
        Task<bool> ColumnExistsAsync(int boardId, int boardColumnId);

        // Inserta la columna al final y devuelve su identificador.
        // Lanza DuplicateBoardColumnNameException o
        // BoardColumnConflictException si SQL rechaza el cambio.
        Task<int> CreateColumnAsync(CreateBoardColumnData data);

        // Asocia un estado a una columna.
        // Lanza BoardColumnConflictException si el estado ya está asignado.
        Task AssignStatusAsync(
            int boardId, int boardColumnId, int workflowStatusId);

        // Quita la asociación entre un estado y una columna del tablero.
        // Devuelve falso si ese estado no estaba asignado a esa columna.
        Task<bool> RemoveStatusAsync(
            int boardId, int boardColumnId, int workflowStatusId);

        Task<bool> UpdateColumnAsync(
    int boardId,
    int boardColumnId,
    string name,
    int? wipLimit);

        // Realiza la eliminación lógica de una columna.
        Task<bool> DeleteColumnAsync(
            int boardId,
            int boardColumnId);

        // Permite subir o bajar una columna dentro del tablero.
        Task<bool> MoveColumnAsync(
            int boardId,
            int boardColumnId,
            bool moveUp);

    }


}
