using System;

namespace JiraClone_EF6.Domain.Models
{
    /// <summary>
    /// Representa la información de un integrante
    /// dentro de un proyecto.
    /// </summary>
    public sealed class ProjectMemberDetails
    {
        public int ProjectMemberId { get; set; }

        public int ProjectId { get; set; }

        public string UserId { get; set; }

        public string UserName { get; set; }

        public string Email { get; set; }

        public string ProjectRole { get; set; }

        public DateTime JoinedAt { get; set; }

        public bool IsOwner { get; set; }
    }
}