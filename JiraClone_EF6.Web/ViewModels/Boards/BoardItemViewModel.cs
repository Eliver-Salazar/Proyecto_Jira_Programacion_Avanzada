using System;

namespace JiraClone_EF6.Web.ViewModels.Boards
{
    /// <summary>
    /// Datos de un tablero que necesitan el listado y el detalle.
    /// No expone nada que la vista no vaya a mostrar.
    /// </summary>
    public sealed class BoardItemViewModel
    {
        public int BoardId { get; set; }
        public int ProjectId { get; set; }
        public string Name { get; set; }

        // Código guardado en SQL: KANBAN o SCRUM.
        public string BoardType { get; set; }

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