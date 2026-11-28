using System.Collections.Generic;

namespace JiraClone_EF6.Domain.Models
{
    /// <summary>
    /// Columna activa de un tablero con los estados que tiene asignados.
    /// Es el modelo que el repositorio entrega a la capa Application.
    /// </summary>
    public sealed class BoardColumnSummary
    {
        public BoardColumnSummary()
        {
            Statuses = new List<BoardStatusItem>();
        }

        public int BoardColumnId { get; set; }
        public int BoardId { get; set; }
        public string Name { get; set; }

        // Orden visual dentro del tablero (único por tablero).
        public int Position { get; set; }

        // Null significa que la columna no tiene límite WIP.
        public int? WipLimit { get; set; }

        public List<BoardStatusItem> Statuses { get; set; }
    }
}
