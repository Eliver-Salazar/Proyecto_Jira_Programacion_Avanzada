using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace JiraClone_EF6.Domain.Interfaces
{
    public interface IDashboardRepository
    {
        Task<DashboardData> ReadAsync(string userId);
    }

    public sealed class DashboardData
    {
        public int Projects { get; set; }
        public List<DashboardGroup> Groups { get; set; }
        public List<DashboardChange> Recent { get; set; }
    }

    public sealed class DashboardGroup
    {
        public string Category { get; set; }
        public string Priority { get; set; }
        public int Amount { get; set; }
    }

    public sealed class DashboardChange
    {
        public int ProjectId { get; set; }
        public string ProjectKey { get; set; }
        public long IssueId { get; set; }
        public int IssueNumber { get; set; }
        public string Title { get; set; }
        public string Field { get; set; }
        public DateTime ChangedAt { get; set; }
    }
}