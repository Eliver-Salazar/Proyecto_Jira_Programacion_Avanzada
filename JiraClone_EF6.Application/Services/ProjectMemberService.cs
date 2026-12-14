using System;
using System.Collections.Generic;
using System.Net.Mail;
using System.Threading.Tasks;
using JiraClone_EF6.Application.Interfaces;
using JiraClone_EF6.Domain.Interfaces;
using JiraClone_EF6.Domain.Models;

namespace JiraClone_EF6.Application.Services
{
    public sealed class ProjectMemberService : IProjectMemberService
    {
        private readonly IProjectMemberRepository _repository;
        private readonly IProjectAccessService _access;

        public ProjectMemberService(
            IProjectMemberRepository repository,
            IProjectAccessService access)
        {
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
            _access = access ?? throw new ArgumentNullException(nameof(access));
        }

        public async Task<List<ProjectMemberDetails>> GetByProjectAsync(
            int projectId, string actorUserId)
        {
            // El listado administrativo contiene correos de los integrantes.
            await EnsureCanManageAsync(projectId, actorUserId);
            return await _repository.GetByProjectAsync(projectId);
        }

        public async Task AddAsync(
            int projectId, string email, string projectRole, string actorUserId)
        {
            // Autorizar antes de consultar si una cuenta existe en Identity.
            await EnsureCanManageAsync(projectId, actorUserId);
            var role = NormalizeRole(projectRole);
            var address = ValidateEmail(email);

            var userId = await _repository.FindUserIdByEmailAsync(address);
            if (string.IsNullOrWhiteSpace(userId))
                throw new ArgumentException("No existe una cuenta registrada con ese correo.");

            await _repository.AddAsync(projectId, userId, role, actorUserId);
        }

        public async Task UpdateRoleAsync(
            int projectId, int projectMemberId, string projectRole, string actorUserId)
        {
            await EnsureCanManageAsync(projectId, actorUserId);
            ValidateMemberId(projectMemberId);
            var role = NormalizeRole(projectRole);
            await _repository.UpdateRoleAsync(projectId, projectMemberId, role, actorUserId);
        }

        public async Task RemoveAsync(
            int projectId, int projectMemberId, string actorUserId)
        {
            await EnsureCanManageAsync(projectId, actorUserId);
            ValidateMemberId(projectMemberId);
            // El repositorio verifica propietario y tareas dentro de la transacción.
            await _repository.RemoveAsync(projectId, projectMemberId, actorUserId);
        }

        private async Task EnsureCanManageAsync(int projectId, string actorUserId)
        {
            if (projectId <= 0 || string.IsNullOrWhiteSpace(actorUserId)
                || !await _access.CanManageAsync(projectId, actorUserId))
            {
                throw new UnauthorizedAccessException(
                    "No tienes permiso para administrar los miembros de este proyecto.");
            }
        }

        private static void ValidateMemberId(int projectMemberId)
        {
            if (projectMemberId <= 0)
                throw new ArgumentException("La membresía seleccionada no es válida.");
        }

        private static string NormalizeRole(string projectRole)
        {
            var role = (projectRole ?? string.Empty).Trim().ToUpperInvariant();
            if (role != "ADMIN" && role != "MEMBER" && role != "VIEWER")
                throw new ArgumentException("Selecciona un rol válido.");
            return role;
        }

        private static string ValidateEmail(string email)
        {
            var address = (email ?? string.Empty).Trim();
            const string message = "Ingresa un correo electrónico válido.";
            if (address.Length == 0 || address.Length > 256)
                throw new ArgumentException(message);

            try
            {
                var parsed = new MailAddress(address);
                if (!string.Equals(parsed.Address, address, StringComparison.OrdinalIgnoreCase))
                    throw new ArgumentException(message);
            }
            catch (FormatException)
            {
                throw new ArgumentException(message);
            }

            return address;
        }
    }
}
