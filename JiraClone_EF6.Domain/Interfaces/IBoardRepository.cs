using System.Collections.Generic;
using System.Threading.Tasks;
using JiraClone_EF6.Domain.Models;

namespace JiraClone_EF6.Domain.Interfaces
{
    /// <summary>
    /// Contrato de persistencia del módulo de tableros.
    /// No verifica permisos: eso corresponde al servicio de Application.
    /// </summary>
    public interface IBoardRepository
    {
        // Devuelve solo tableros activos del proyecto, ordenados por nombre.
        // El servicio pide un registro adicional para saber si hay otra página.
        Task<List<BoardSummary>> GetByProjectAsync(
            int projectId, int skip, int take);

        // Devuelve null si el tablero no existe, está inactivo
        // o pertenece a otro proyecto.
        Task<BoardSummary> GetByIdAsync(int projectId, int boardId);

        // Permite avisar de duplicados antes de guardar.
        // Incluye tableros inactivos porque la restricción SQL los cuenta.
        Task<bool> NameExistsAsync(int projectId, string name);

        // Inserta el tablero y devuelve su identificador.
        // Lanza DuplicateBoardNameException si SQL rechaza el nombre.
        Task<int> CreateAsync(CreateBoardData data);
    }
}