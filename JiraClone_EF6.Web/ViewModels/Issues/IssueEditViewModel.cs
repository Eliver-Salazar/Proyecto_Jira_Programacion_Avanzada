using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Web.Mvc;

namespace JiraClone_EF6.Web.ViewModels.Issues
{
    public sealed class IssueEditViewModel
    {
        public IssueEditViewModel()
        {
            IssueTypes = new List<SelectListItem>();
            Priorities = new List<SelectListItem>();
            Members = new List<SelectListItem>();
        }

        [Range(1, int.MaxValue, ErrorMessage = "Proyecto inválido.")]
        public int ProjectId { get; set; }

        [Range(typeof(long), "1", "9223372036854775807", ErrorMessage = "Tarea inválida.")]
        public long IssueId { get; set; }

        // Versión original codificada en Base64 para el campo oculto.
        [Required(ErrorMessage = "Volvé a abrir la tarea para obtener su versión.")]
        [StringLength(12, MinimumLength = 12, ErrorMessage = "Versión inválida.")]
        public string RowVersionBase64 { get; set; }

        [Required(ErrorMessage = "Seleccione el tipo.")]
        [Display(Name = "Tipo")]
        public int? IssueTypeId { get; set; }

        [Required(ErrorMessage = "Seleccione la prioridad.")]
        [Display(Name = "Prioridad")]
        public int? IssuePriorityId { get; set; }

        [Required(ErrorMessage = "Ingrese el título.")]
        [StringLength(250, ErrorMessage = "Máximo 250 caracteres.")]
        [Display(Name = "Título")]
        public string Title { get; set; }

        [StringLength(4000, ErrorMessage = "Máximo 4000 caracteres.")]
        [Display(Name = "Descripción")]
        public string Description { get; set; }

        [Display(Name = "Responsable")]
        public string AssigneeUserId { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Fecha de vencimiento")]
        public DateTime? DueDate { get; set; }

        // Datos solo de presentación; se recargan en cada solicitud.
        public string IssueKey { get; set; }
        public string ProjectKey { get; set; }
        public string ProjectName { get; set; }
        public IEnumerable<SelectListItem> IssueTypes { get; set; }
        public IEnumerable<SelectListItem> Priorities { get; set; }
        public IEnumerable<SelectListItem> Members { get; set; }
    }
}
