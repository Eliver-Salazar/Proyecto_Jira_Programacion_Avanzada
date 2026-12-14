using System.Collections.Generic;
using System.Threading.Tasks;
using JiraClone_EF6.Domain.Models;

namespace JiraClone_EF6.Domain.Interfaces
{
    /// <summary>
    /// Define las operaciones de acceso a datos
    /// para la administración de miembros de proyectos.
    /// </summary>
    public interface IProjectMemberRepository
    {
        // Consultar todos los integrantes del proyecto.
        Task<List<ProjectMemberDetails>> GetByProjectAsync(
            int projectId);

        // Consultar una membresía específica del proyecto.
        Task<ProjectMemberDetails> GetByIdAsync(
            int projectId,
            int projectMemberId);

        // Buscar el identificador de un usuario registrado
        // mediante su correo electrónico.
        Task<string> FindUserIdByEmailAsync(
            string email);

        // Verificar si el usuario ya pertenece al proyecto.
        Task<bool> IsMemberAsync(
            int projectId,
            string userId);

        // Incorporar un usuario al proyecto.
        Task AddAsync(
            int projectId,
            string userId,
            string projectRole,
            string actorUserId);

        // Cambiar el rol de una membresía existente.
        Task UpdateRoleAsync(
            int projectId,
            int projectMemberId,
            string projectRole,
            string actorUserId);

        // Verificar si el integrante tiene tareas
        // relacionadas que impidan su retiro.
        Task<bool> HasRelatedIssuesAsync(
            int projectId,
            string userId);

        // Retirar un integrante del proyecto.
        Task RemoveAsync(
            int projectId,
            int projectMemberId,
            string actorUserId);
    }
}