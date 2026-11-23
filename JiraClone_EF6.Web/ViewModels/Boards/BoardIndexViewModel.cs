using System.Collections.Generic;

namespace JiraClone_EF6.Web.ViewModels.Boards
{
    /// <summary>
    /// Datos y navegación del listado paginado de tableros.
    /// </summary>
    public sealed class BoardIndexViewModel
    {
        public BoardIndexViewModel()
        {
            Boards = new List<BoardItemViewModel>();
        }

        public int ProjectId { get; set; }
        public List<BoardItemViewModel> Boards { get; set; }
        public int Page { get; set; }
        public bool HasNextPage { get; set; }

        // Solo controla si se muestra el botón de crear.
        // La autorización real se vuelve a comprobar en el servidor.
        public bool CanCreate { get; set; }
    }
}