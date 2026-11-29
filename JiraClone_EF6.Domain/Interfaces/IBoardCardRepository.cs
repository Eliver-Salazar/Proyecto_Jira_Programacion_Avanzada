using System.Collections.Generic;
using System.Threading.Tasks;
using JiraClone_EF6.Domain.Models;

namespace JiraClone_EF6.Domain.Interfaces
{
    /// <summary>
    /// Lectura de las tarjetas de un tablero.
    /// No verifica permisos ni que el tablero pertenezca al proyecto:
    /// eso corresponde al servicio de Application.
    /// </summary>
    public interface IBoardCardRepository
    {
        // Tareas del proyecto cuyo estado está asignado a alguna columna
        // del tablero. Las tareas con un estado sin columna no aparecen.
        // Devuelve como máximo "take" tarjetas, sin ordenar por posición.
        Task<List<BoardCardSummary>> GetCardsAsync(
            int projectId, int boardId, int take);
    }
}
