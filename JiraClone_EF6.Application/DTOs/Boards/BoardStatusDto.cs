namespace JiraClone_EF6.Application.DTOs.Boards
{
    /// <summary>
    /// Estado del flujo de trabajo para mostrar en la configuración
    /// de un tablero.
    /// </summary>
    public sealed class BoardStatusDto
    {
        public int WorkflowStatusId { get; set; }
        public string Name { get; set; }

        // TODO, IN_PROGRESS o DONE.
        public string Category { get; set; }
    }
}
