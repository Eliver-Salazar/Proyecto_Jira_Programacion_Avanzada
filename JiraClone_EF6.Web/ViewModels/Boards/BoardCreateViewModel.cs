using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Web.Mvc;

namespace JiraClone_EF6.Web.ViewModels.Boards
{
    /// <summary>
    /// Campos editables del formulario de creación de tableros.
    /// No recibe usuario, estado ni fechas desde el navegador.
    /// </summary>
    public sealed class BoardCreateViewModel
    {
        public BoardCreateViewModel()
        {
            // Valor inicial del desplegable.
            BoardType = "KANBAN";
        }

        // Llega desde un campo oculto. No concede permisos por sí mismo:
        // el servicio comprueba el acceso con el usuario de la sesión.
        public int ProjectId { get; set; }

        [Required(ErrorMessage = "Ingrese el nombre.")]
        [StringLength(150, ErrorMessage = "Máximo 150 caracteres.")]
        [Display(Name = "Nombre")]
        public string Name { get; set; }

        [StringLength(500, ErrorMessage = "Máximo 500 caracteres.")]
        [Display(Name = "Descripción")]
        public string Description { get; set; }

        [Required(ErrorMessage = "Seleccione el tipo de tablero.")]
        [Display(Name = "Tipo de tablero")]
        public string BoardType { get; set; }

        // Propiedad de solo lectura: el binder de MVC la ignora al recibir el POST.
        public IEnumerable<SelectListItem> BoardTypeOptions
        {
            get
            {
                return new[]
                {
                    new SelectListItem { Value = "KANBAN", Text = "Kanban" },
                    new SelectListItem { Value = "SCRUM", Text = "Scrum" }
                };
            }
        }
    }
}