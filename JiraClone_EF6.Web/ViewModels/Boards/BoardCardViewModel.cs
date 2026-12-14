namespace JiraClone_EF6.Web.ViewModels.Boards
{
    /// <summary>
    /// Tarjeta lista para dibujarse dentro de una columna.
    /// </summary>
    public sealed class BoardCardViewModel
    {
        public long IssueId { get; set; }

        // Clave legible, por ejemplo APP-12.
        public string IssueKey { get; set; }

        public string Title { get; set; }
        public string AssigneeName { get; set; }
        public string PriorityName { get; set; }
    }
}