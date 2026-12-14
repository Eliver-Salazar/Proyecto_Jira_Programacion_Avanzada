namespace JiraClone_EF6.Application.DTOs.Boards
{
    /// <summary>
    /// Tarjeta para mostrar en un tablero.
    /// </summary>
    public sealed class BoardCardDto
    {
        public long IssueId { get; set; }

        // Columna donde debe dibujarse la tarjeta.
        public int BoardColumnId { get; set; }

        // Clave legible, por ejemplo APP-12.
        public string IssueKey { get; set; }

        public string Title { get; set; }
        public string AssigneeName { get; set; }
        public string PriorityName { get; set; }
    }
}