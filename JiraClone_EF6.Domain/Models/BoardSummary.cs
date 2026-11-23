using System;

namespace JiraClone_EF6.Domain.Models
{
    /// <summary>
    /// Datos básicos de un tablero, sin depender de Entity Framework.
    /// Es el modelo que el repositorio entrega a la capa Application.
    /// </summary>
    public sealed class BoardSummary
    {
        public int BoardId { get; set; }
        public int ProjectId { get; set; }
        public string Name { get; set; }

        // Código tal como lo guarda SQL Server: KANBAN o SCRUM.
        public string BoardType { get; set; }
    }
}