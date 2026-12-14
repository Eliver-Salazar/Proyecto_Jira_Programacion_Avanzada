using System;

namespace JiraClone_EF6.Domain.Models
{
    public sealed class IssueHistoryRow
    {
        public long IssueHistoryId { get; set; }
        public string ActorName { get; set; }
        public string FieldName { get; set; }
        public string OldValue { get; set; }
        public string NewValue { get; set; }
        public DateTime ChangedAt { get; set; }
    }
}