using System.Data.Entity;
using System.Linq;
using System.Threading.Tasks;
using JiraClone_EF6.Domain.Interfaces;

namespace JiraClone_EF6.Infrastructure.Repositories
{
    public sealed class DashboardRepository : IDashboardRepository
    {
        private readonly JiraCloneDBEntities1 _db;
        public DashboardRepository(JiraCloneDBEntities1 db) { _db = db; }

        public async Task<DashboardData> ReadAsync(string userId)
        {
            // Mismo alcance que Mis proyectos, sin paginación.
            var projects = _db.Projects.Where(p => p.IsActive &&
                (p.OwnerUserId == userId || p.ProjectMembers.Any(m =>
                    m.UserId == userId && (m.ProjectRole == "ADMIN" ||
                    m.ProjectRole == "MEMBER" || m.ProjectRole == "VIEWER"))));
            var ids = projects.Select(p => p.ProjectId);
            var issues = _db.Issues.Where(i => ids.Contains(i.ProjectId));
            var data = new DashboardData();
            data.Projects = await projects.CountAsync();
            data.Groups = await issues.GroupBy(i => new {
                i.WorkflowStatuses.StatusCategory,
                Priority = i.IssuePriorities.Name
            }).Select(g => new DashboardGroup
            {
                Category = g.Key.StatusCategory,
                Priority = g.Key.Priority,
                Amount = g.Count()
            }).ToListAsync();

            data.Recent = await (from h in _db.IssueHistory
                                 join i in issues on h.IssueId equals i.IssueId
                                 orderby h.ChangedAt descending, h.IssueHistoryId descending
                                 select new DashboardChange
                                 {
                                     ProjectId = i.ProjectId,
                                     ProjectKey = i.Projects.ProjectKey,
                                     IssueId = i.IssueId,
                                     IssueNumber = i.IssueNumber,
                                     Title = i.Title,
                                     Field = h.FieldName,
                                     ChangedAt = h.ChangedAt
                                 }).Take(6).ToListAsync();
            return data;
        }
    }
}