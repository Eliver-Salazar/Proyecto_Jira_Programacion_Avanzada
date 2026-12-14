using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using JiraClone_EF6.Domain.Models;

namespace JiraClone_EF6.Web.ViewModels.Projects
{
    public sealed class ProjectMembersViewModel
    {
        public int ProjectId { get; set; }
        public string ProjectKey { get; set; }
        public string Name { get; set; }

        public List<ProjectMemberDetails> Members { get; set; }
        public AddProjectMemberInput NewMember { get; set; }

        public ProjectMembersViewModel()
        {
            Members = new List<ProjectMemberDetails>();
            NewMember = new AddProjectMemberInput { ProjectRole = "VIEWER" };
        }

        // El controlador recibe únicamente los campos de alta en el POST.
        public sealed class AddProjectMemberInput
        {
            [Display(Name = "Correo electrónico")]
            [Required(ErrorMessage = "Ingrese el correo del usuario registrado.")]
            [StringLength(256, ErrorMessage = "El correo admite hasta 256 caracteres.")]
            [EmailAddress(ErrorMessage = "Ingrese un correo electrónico válido.")]
            public string Email { get; set; }

            [Display(Name = "Rol en el proyecto")]
            [Required(ErrorMessage = "Seleccione un rol.")]
            [RegularExpression("^(ADMIN|MEMBER|VIEWER)$",
                ErrorMessage = "Seleccione ADMIN, MEMBER o VIEWER.")]
            public string ProjectRole { get; set; }
        }
    }
}
