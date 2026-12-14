using System;

namespace JiraClone_EF6.Domain.Models
{
    /// <summary>
    /// Contiene los datos necesarios para actualizar
    /// una tarea existente dentro de un proyecto.
    /// </summary>
    public sealed class UpdateIssueData
    {
        // Identificación del proyecto y la tarea.
        public int ProjectId { get; set; }

        public long IssueId { get; set; }

        // Información editable.
        public string Title { get; set; }

        public string Description { get; set; }

        public int IssueTypeId { get; set; }

        public int IssuePriorityId { get; set; }

        // Puede quedar sin responsable.
        public string AssigneeUserId { get; set; }

        // El vencimiento es opcional.
        public DateTime? DueDate { get; set; }

        // Usuario autenticado que solicita la modificación.
        public string UpdatedByUserId { get; set; }

        // Versión original para detectar modificaciones concurrentes.
        public byte[] RowVersion { get; set; }
    }
}