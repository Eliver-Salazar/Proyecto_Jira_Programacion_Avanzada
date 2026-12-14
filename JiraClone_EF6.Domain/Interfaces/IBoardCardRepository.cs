using System.Collections.Generic;
using System.Threading.Tasks;
using JiraClone_EF6.Domain.Models;

namespace JiraClone_EF6.Domain.Interfaces
{
    /// <summary>
    /// Lectura de las tarjetas de un tablero y registro de su posición.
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

        // Bloquea la fila de la columna hasta que termine la transacción
        // actual, para que dos movimientos simultáneos hacia la misma columna
        // se ejecuten uno tras otro y no superen el límite WIP.
        // Debe llamarse dentro de una IBoardTransaction.
        Task LockColumnAsync(int boardColumnId);

        // Cantidad de tareas del proyecto cuyo estado pertenece a la columna.
        Task<int> CountCardsInColumnAsync(
            int projectId, int boardId, int boardColumnId);

        // Posición que deja una tarjeta al final de la columna: la mayor
        // posición guardada en ella más uno (1 si ninguna tiene posición).
        Task<decimal> GetNextPositionAsync(
            int projectId, int boardId, int boardColumnId);

        // Guarda o actualiza la posición de una tarea en el tablero.
        Task SetPositionAsync(
            int projectId, int boardId, long issueId, decimal position);
    }
}
