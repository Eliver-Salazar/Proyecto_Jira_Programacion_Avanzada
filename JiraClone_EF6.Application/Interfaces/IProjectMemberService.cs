using System.Collections.Generic;
using System.Threading.Tasks;
using JiraClone_EF6.Domain.Models;

namespace JiraClone_EF6.Application.Interfaces
{
    // actorUserId siempre procede de la identidad autenticada del servidor.
    public interface IProjectMemberService
    {
        Task<List<ProjectMemberDetails>> GetByProjectAsync(
            int projectId, string actorUserId);

        Task AddAsync(
            int projectId, string email, string projectRole, string actorUserId);

        Task UpdateRoleAsync(
            int projectId, int projectMemberId, string projectRole, string actorUserId);

        Task RemoveAsync(
            int projectId, int projectMemberId, string actorUserId);
    }
}
