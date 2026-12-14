using System;
using System.Collections.Generic;

namespace JiraClone_EF6.Web.ViewModels.Boards
{
    /// <summary>
    /// Datos de la pantalla de solo lectura de un tablero.
    /// </summary>
    public sealed class BoardViewViewModel
    {
        public BoardViewViewModel()
        {
            Columns = new List<BoardViewColumnViewModel>();
        }

        public int ProjectId { get; set; }
        public int BoardId { get; set; }
        public string Name { get; set; }
        public bool CanMove { get; set; }

        // Código guardado en SQL: KANBAN o SCRUM.
        public string BoardType { get; set; }

        public List<BoardViewColumnViewModel> Columns { get; set; }

        // Verdadero si había más tarjetas de las que se muestran.
        public bool HasMoreCards { get; set; }

        // Texto legible para mostrar en pantalla.
        public string BoardTypeLabel
        {
            get
            {
                return string.Equals(
                    BoardType, "SCRUM", StringComparison.OrdinalIgnoreCase)
                    ? "Scrum"
                    : "Kanban";
            }
        }
    }
}
