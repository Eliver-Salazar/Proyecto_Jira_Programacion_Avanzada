using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Data.SqlClient;
using System.Linq;
using System.Threading.Tasks;
using JiraClone_EF6.Domain.Interfaces;
using JiraClone_EF6.Domain.Models;

namespace JiraClone_EF6.Infrastructure.Repositories
{
    public sealed class ProjectMemberRepository : IProjectMemberRepository
    {
        private readonly JiraCloneDBEntities1 _context;
        private readonly IProjectAccessRepository _access;

        public ProjectMemberRepository(
            JiraCloneDBEntities1 context,
            IProjectAccessRepository access)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _access = access ?? throw new ArgumentNullException(nameof(access));
        }

        // El servicio debe autorizar al administrador antes de consultar correos.
        // Identity comparte la base de datos, pero no forma parte del EDMX.
        private const string MemberQuery = @"
            SELECT m.ProjectMemberId, m.ProjectId, m.UserId,
                   u.UserName, u.Email, m.ProjectRole, m.JoinedAt,
                   CAST(CASE WHEN p.OwnerUserId = m.UserId
                             THEN 1 ELSE 0 END AS bit) AS IsOwner
            FROM dbo.ProjectMembers AS m
            INNER JOIN dbo.Projects AS p ON p.ProjectId = m.ProjectId
            INNER JOIN dbo.AspNetUsers AS u ON u.Id = m.UserId
            WHERE m.ProjectId = @projectId AND p.IsActive = 1";

        public Task<List<ProjectMemberDetails>> GetByProjectAsync(int projectId)
        {
            return _context.Database.SqlQuery<ProjectMemberDetails>(
                MemberQuery + " ORDER BY IsOwner DESC, u.UserName, m.ProjectMemberId",
                new SqlParameter("@projectId", SqlDbType.Int) { Value = projectId })
                .ToListAsync();
        }

        public Task<ProjectMemberDetails> GetByIdAsync(int projectId, int projectMemberId)
        {
            return _context.Database.SqlQuery<ProjectMemberDetails>(
                MemberQuery + " AND m.ProjectMemberId = @memberId",
                new SqlParameter("@projectId", SqlDbType.Int) { Value = projectId },
                new SqlParameter("@memberId", SqlDbType.Int) { Value = projectMemberId })
                .SingleOrDefaultAsync();
        }

        public async Task<string> FindUserIdByEmailAsync(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return null;

            email = email.Trim();
            if (email.Length > 256)
                throw new ArgumentException("El correo supera los 256 caracteres.");

            var matches = await _context.Database.SqlQuery<string>(
                @"SELECT TOP (2) Id FROM dbo.AspNetUsers
                  WHERE UPPER(Email) = UPPER(@email)",
                new SqlParameter("@email", SqlDbType.NVarChar, 256) { Value = email })
                .ToListAsync();

            if (matches.Count > 1)
                throw new ArgumentException("El correo corresponde a varias cuentas.");

            return matches.SingleOrDefault();
        }

        public Task<bool> IsMemberAsync(int projectId, string userId)
        {
            return _context.ProjectMembers.AnyAsync(m =>
                m.ProjectId == projectId && m.UserId == userId);
        }

        public Task<bool> HasRelatedIssuesAsync(int projectId, string userId)
        {
            return _context.Issues.AnyAsync(i =>
                i.ProjectId == projectId &&
                (i.ReporterUserId == userId || i.AssigneeUserId == userId));
        }

        public Task AddAsync(int projectId, string userId, string projectRole,
            string actorUserId)
        {
            return WriteAsync(projectId, actorUserId, async () =>
            {
                ValidateRole(projectRole);
                if (string.IsNullOrWhiteSpace(userId) || userId.Length > 128)
                    throw new ArgumentException("El usuario no es válido.");

                if (await IsMemberAsync(projectId, userId))
                    throw new ArgumentException("El usuario ya pertenece al proyecto.");

                if (await _context.Projects.AnyAsync(p =>
                    p.ProjectId == projectId && p.OwnerUserId == userId))
                    throw new ArgumentException("El propietario ya administra el proyecto.");

                var exists = await _context.Database.SqlQuery<int>(
                    "SELECT COUNT(*) FROM dbo.AspNetUsers WHERE Id = @userId",
                    new SqlParameter("@userId", SqlDbType.NVarChar, 128) { Value = userId })
                    .SingleAsync();

                if (exists != 1)
                    throw new ArgumentException("La cuenta seleccionada no existe.");

                _context.ProjectMembers.Add(new ProjectMembers
                {
                    ProjectId = projectId,
                    UserId = userId,
                    ProjectRole = projectRole,
                    JoinedAt = DateTime.UtcNow
                });
            });
        }

        public Task UpdateRoleAsync(int projectId, int projectMemberId,
            string projectRole, string actorUserId)
        {
            return WriteAsync(projectId, actorUserId, async () =>
            {
                ValidateRole(projectRole);
                var member = await GetEditableMemberAsync(projectId, projectMemberId);
                member.ProjectRole = projectRole;
            });
        }

        public Task RemoveAsync(int projectId, int projectMemberId, string actorUserId)
        {
            return WriteAsync(projectId, actorUserId, async () =>
            {
                var member = await GetEditableMemberAsync(projectId, projectMemberId);
                if (await HasRelatedIssuesAsync(projectId, member.UserId))
                    throw new ArgumentException(
                        "El integrante figura como creador o responsable de tareas del proyecto.");

                _context.ProjectMembers.Remove(member);
            });
        }

        private async Task<ProjectMembers> GetEditableMemberAsync(
            int projectId, int projectMemberId)
        {
            var member = await _context.ProjectMembers.SingleOrDefaultAsync(m =>
                m.ProjectId == projectId && m.ProjectMemberId == projectMemberId);

            if (member == null)
                throw new ArgumentException("La membresía no existe en este proyecto.");

            if (await _context.Projects.AnyAsync(p =>
                p.ProjectId == projectId && p.OwnerUserId == member.UserId))
                throw new ArgumentException("No se puede modificar ni retirar al propietario.");

            return member;
        }

        private static void ValidateRole(string role)
        {
            if (role != "ADMIN" && role != "MEMBER" && role != "VIEWER")
                throw new ArgumentException("El rol seleccionado no es válido.");
        }

        private async Task WriteAsync(int projectId, string actorUserId, Func<Task> change)
        {
            if (projectId <= 0 || string.IsNullOrWhiteSpace(actorUserId))
                throw new UnauthorizedAccessException();

            using (var transaction = _context.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                // Serializar las modificaciones de miembros del mismo proyecto.
                var id = await _context.Database.SqlQuery<int>(
                    @"SELECT ProjectId FROM dbo.Projects WITH (UPDLOCK)
                      WHERE ProjectId = @projectId AND IsActive = 1",
                    new SqlParameter("@projectId", SqlDbType.Int) { Value = projectId })
                    .SingleOrDefaultAsync();

                if (id == 0 || !await _access.CanManageAsync(projectId, actorUserId))
                    throw new UnauthorizedAccessException();

                await change();
                await _context.SaveChangesAsync();
                transaction.Commit();
                // Si se produce una excepción, Dispose revierte la transacción.
            }
        }
    }
}



