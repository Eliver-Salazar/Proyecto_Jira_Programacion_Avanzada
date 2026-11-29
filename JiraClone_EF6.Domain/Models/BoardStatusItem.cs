using System;

namespace JiraClone_EF6.Domain.Models
{
    /// <summary>
    /// Estado del flujo de trabajo visto desde un tablero.
    /// Se usa tanto para los estados ya asignados a una columna como
    /// para los que todavía están disponibles.
    /// </summary>
    public sealed class BoardStatusItem
    {
        public int WorkflowStatusId { get; set; }
        public string Name { get; set; }

        // TODO, IN_PROGRESS o DONE, según dbo.WorkflowStatuses.
        public string Category { get; set; }
    }
}
