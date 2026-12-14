using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

using System.ComponentModel.DataAnnotations;

namespace JiraClone_EF6.Web.ViewModels.Boards
{
    public sealed class BoardColumnEditViewModel
    {
        public int ProjectId { get; set; }
        public int BoardId { get; set; }
        public int BoardColumnId { get; set; }

        [Required(ErrorMessage = "El nombre es obligatorio.")]
        [StringLength(100)]
        [Display(Name = "Nombre de la columna")]
        public string Name { get; set; }

        [Range(1, int.MaxValue,
            ErrorMessage = "El límite WIP debe ser mayor que cero.")]
        [Display(Name = "Límite WIP")]
        public int? WipLimit { get; set; }
    }
}
