using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Threading.Tasks;
using JiraClone_EF6.Domain.Interfaces;
using JiraClone_EF6.Domain.Models;
namespace JiraClone_EF6.Infrastructure.Repositories
{
    public sealed class IssueCommentRepository : IIssueCommentRepository
    {
        private readonly JiraCloneDBEntities1 _context;
        public IssueCommentRepository(JiraCloneDBEntities1 context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }
        public Task<bool> IssueBelongsToProjectAsync(int projectId, long issueId)
        {
            return _context.Issues.AsNoTracking().AnyAsync(i =>
                i.IssueId == issueId && i.ProjectId == projectId);
        }
        public Task<List<IssueCommentRecord>> GetByIssueAsync(long issueId, int skip, int take)
        {
            return _context.IssueComments.AsNoTracking()
                .Where(c => c.IssueId == issueId && !c.IsDeleted)
                .OrderBy(c => c.CreatedAt).ThenBy(c => c.IssueCommentId)
                .Skip(skip).Take(take)
                .Select(c => new IssueCommentRecord
                {
                    IssueCommentId = c.IssueCommentId,
                    IssueId = c.IssueId,
                    AuthorUserId = c.AuthorUserId,
                    Content = c.Content,
                    CreatedAt = c.CreatedAt,
                    RowVersion = c.RowVersion,
                    IsEdited = c.IsEdited
                }).ToListAsync();
        }
        public async Task<long> AddAsync(long issueId, string content, string authorUserId)
        {
            var comment = new IssueComments
            {
                IssueId = issueId,
                AuthorUserId = authorUserId,
                Content = content,
                CreatedAt = DateTime.UtcNow,
                IsEdited = false,
                IsDeleted = false
            };
            _context.IssueComments.Add(comment);
            // Avisar a seguidores que todavía tienen acceso al proyecto.
            var issue = await _context.Issues.SingleAsync(x => x.IssueId == issueId);
            var recipients = await _context.IssueWatchers.Where(w => w.IssueId == issueId && w.UserId != authorUserId &&
                _context.Projects.Any(p => p.ProjectId == issue.ProjectId && p.IsActive) &&
                (_context.ProjectMembers.Any(m => m.ProjectId == issue.ProjectId && m.UserId == w.UserId && (m.ProjectRole == "ADMIN" || m.ProjectRole == "MEMBER" || m.ProjectRole == "VIEWER")) ||
                 _context.Projects.Any(p => p.ProjectId == issue.ProjectId && p.IsActive && p.OwnerUserId == w.UserId)))
                .Select(w => w.UserId).Distinct().ToListAsync();
            foreach (var recipient in recipients)
                _context.Notifications.Add(new Notifications
                {
                    UserId = recipient,
                    IssueId = issueId,
                    NotificationType = "ISSUE_COMMENTED",
                    Title = "Nuevo comentario en una tarea que sigue",
                    Message = "Se publicó un comentario en la tarea #" + issueId,
                    CreatedAt = DateTime.UtcNow,
                    IsRead = false
                });
            await _context.SaveChangesAsync();
            return comment.IssueCommentId;
        }
    }
}