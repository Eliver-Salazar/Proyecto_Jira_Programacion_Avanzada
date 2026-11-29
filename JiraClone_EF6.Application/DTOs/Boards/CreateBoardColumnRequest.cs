namespace JiraClone_EF6.Application.DTOs.Boards
{
    /// <summary>
    /// Datos para crear una columna. El usuario no viaja aquí:
    /// el servicio lo recibe aparte, desde la sesión autenticada.
    /// </summary>
    public sealed class CreateBoardColumnRequest
    {
        public int ProjectId { get; set; }
        public int BoardId { get; set; }
        public string Name { get; set; }

        // Opcional. Si se indica, debe ser mayor que cero.
        public int? WipLimit { get; set; }
    }
}
