namespace JiraClone_EF6.Application.DTOs.Boards
{
    /// <summary>
    /// Datos para mover una tarjeta a otra columna. El usuario no viaja aquí:
    /// el servicio lo recibe aparte, desde la sesión autenticada.
    /// </summary>
    public sealed class MoveBoardCardRequest
    {
        public int ProjectId { get; set; }
        public int BoardId { get; set; }

        // Las tareas usan identificadores de tipo long.
        public long IssueId { get; set; }

        public int TargetBoardColumnId { get; set; }
    }
}
