using System.ComponentModel.DataAnnotations;

namespace JiraClone_EF6.Web.ViewModels.Boards
{
    /// <summary>
    /// Campos editables del formulario de nueva columna.
    /// No recibe usuario, posición ni estado desde el navegador.
    /// </summary>
    public sealed class BoardColumnCreateViewModel
    {
        // Llegan desde campos ocultos. No conceden permisos por sí mismos:
        // el servicio comprueba el acceso con el usuario de la sesión.
        public int ProjectId { get; set; }
        public int BoardId { get; set; }

        [Required(ErrorMessage = "Ingrese el nombre.")]
        [StringLength(100, ErrorMessage = "Máximo 100 caracteres.")]
        [Display(Name = "Nombre")]
        public string Name { get; set; }

        [Range(1, 1000000,
            ErrorMessage = "El límite debe ser un número entero mayor que cero.")]
        [Display(Name = "Límite WIP (opcional)")]
        public int? WipLimit { get; set; }
    }
}
