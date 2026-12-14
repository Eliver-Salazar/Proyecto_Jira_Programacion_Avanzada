using System;
using System.Collections.Generic;
namespace JiraClone_EF6.Domain.Models
{
    public sealed class CollaborationItem
    {
        public int? ProjectId { get; set; }
        public long? IssueId { get; set; }
        public string NoticeTitle { get; set; }
        public string IssueKey { get; set; }
        public long Id { get; set; }
        public string Text { get; set; }
        public string UserId { get; set; }
        public string Version { get; set; }
        public DateTime Date { get; set; }
        public int Minutes { get; set; }
        public bool Selected { get; set; }
    }
    public sealed class AttachmentItem
    {
        public long Id { get; set; }
        public string FileName { get; set; }
        public string UserId { get; set; }
        public long SizeBytes { get; set; }
        public DateTime Date { get; set; }
    }
    public sealed class CollaborationData
    {
        public List<CollaborationItem> Comments { get; set; }
        public List<CollaborationItem> Labels { get; set; }
        public List<CollaborationItem> Watchers { get; set; }
        public List<CollaborationItem> WorkLogs { get; set; }
        public List<AttachmentItem> Attachments { get; set; }
        public bool AllowsAttachments { get; set; }
        public bool CanWrite { get; set; }
        public bool CanManage { get; set; }
        public bool Following { get; set; }
    }
}