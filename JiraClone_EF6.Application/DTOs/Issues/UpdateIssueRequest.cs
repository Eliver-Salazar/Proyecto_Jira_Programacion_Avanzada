using System;

namespace JiraClone_EF6.Application.DTOs.Issues
{
    /// <summary>
    /// Contiene la información necesaria para editar
    /// una tarea existente dentro de un proyecto.
    /// </summary>
    public sealed class UpdateIssueRequest
    {
        // Identificación del proyecto y la tarea.
        public int ProjectId { get; set; }

        public long IssueId { get; set; }

        // Información editable.
        public string Title { get; set; }

        public string Description { get; set; }

        public int IssueTypeId { get; set; }

        public int IssuePriorityId { get; set; }

        // La tarea puede quedar sin responsable.
        public string AssigneeUserId { get; set; }

        // Fecha de vencimiento opcional.
        public DateTime? DueDate { get; set; }

        // Control de concurrencia optimista.
        public byte[] RowVersion { get; set; }
    }
}