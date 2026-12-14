using System;

namespace JiraClone_EF6.Application.DTOs.Issues
{
    public sealed class IssueHistoryDto
    {
        public long IssueHistoryId { get; set; }
        public string ActorName { get; set; }
        public string FieldName { get; set; }
        public string OldValue { get; set; }
        public string NewValue { get; set; }
        public DateTime ChangedAt { get; set; }
    }
}