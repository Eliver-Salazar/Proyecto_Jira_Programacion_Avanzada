namespace JiraClone_EF6.Domain.Models
{
    /// <summary>
    /// Tarjeta de un tablero: una tarea del proyecto cuyo estado está
    /// asignado a una columna. No depende de Entity Framework.
    /// </summary>
    public sealed class BoardCardSummary
    {
        public long IssueId { get; set; }

        // Columna del tablero que contiene al estado actual de la tarea.
        public int BoardColumnId { get; set; }

        // Se usa para ordenar cuando la tarea no tiene posición guardada.
        public int IssueNumber { get; set; }

        // Clave legible, por ejemplo APP-12.
        public string IssueKey { get; set; }

        public string Title { get; set; }
        public string AssigneeUserId { get; set; }
        public string PriorityName { get; set; }

        // Null si la tarea todavía no tiene posición en este tablero.
        public decimal? Position { get; set; }
    }
}