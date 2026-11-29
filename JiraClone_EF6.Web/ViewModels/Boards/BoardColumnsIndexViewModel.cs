using System.Collections.Generic;
using System.Web.Mvc;

namespace JiraClone_EF6.Web.ViewModels.Boards
{
    /// <summary>
    /// Datos de la pantalla de configuración de columnas de un tablero.
    /// </summary>
    public sealed class BoardColumnsIndexViewModel
    {
        public BoardColumnsIndexViewModel()
        {
            Columns = new List<BoardColumnItemViewModel>();
            AvailableStatuses = new List<SelectListItem>();
        }

        public int ProjectId { get; set; }
        public int BoardId { get; set; }
        public List<BoardColumnItemViewModel> Columns { get; set; }

        // Estados que aún no están en ninguna columna. Solo se llena
        // para quien puede administrar el proyecto.
        public List<SelectListItem> AvailableStatuses { get; set; }

        // Solo controla qué formularios se muestran.
        // La autorización real se vuelve a comprobar en el servidor.
        public bool CanManage { get; set; }
    }
}
