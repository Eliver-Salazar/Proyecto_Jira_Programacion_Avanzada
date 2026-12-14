using System;
using System.Linq;
using System.Data.Entity;
using System.Threading.Tasks;
using System.Collections.Generic;
using JiraClone_EF6.Domain.Interfaces;
using JiraClone_EF6.Domain.Models;
namespace JiraClone_EF6.Infrastructure.Repositories
{
    public sealed class CollaborationRepository : ICollaborationRepository
    {
        private readonly JiraCloneDBEntities1 db;
        public CollaborationRepository(JiraCloneDBEntities1 db) { this.db = db; }
        public Task<bool> BelongsAsync(int p, long i) { return db.Issues.AnyAsync(x => x.ProjectId == p && x.IssueId == i); }
        public async Task<CollaborationData> ReadAsync(int p, long i, string u, int skip)
        {
            var comments = await db.IssueComments.AsNoTracking().Where(x => x.IssueId == i && !x.IsDeleted).OrderByDescending(x => x.IssueCommentId).Skip(skip).Take(20).ToListAsync();
            var labels = await db.Labels.AsNoTracking().Where(x => x.ProjectId == p && x.IsActive).OrderBy(x => x.LabelId).Skip(skip).Take(20).ToListAsync();
            var assigned = await db.IssueLabels.Where(x => x.ProjectId == p && x.IssueId == i).Select(x => x.LabelId).ToListAsync();
            var watchers = await db.IssueWatchers.AsNoTracking().Where(x => x.IssueId == i).OrderBy(x => x.IssueWatcherId).Skip(skip).Take(20).ToListAsync();
            var logs = await db.IssueWorkLogs.AsNoTracking().Where(x => x.IssueId == i).OrderByDescending(x => x.IssueWorkLogId).Skip(skip).Take(20).ToListAsync();
            // Consultar únicamente metadata de la tarea autorizada; no exponer rutas físicas.
            var allowsAttachments = await db.ProjectSettings.AnyAsync(x => x.ProjectId == p && x.AllowAttachments);
            var attachments = new List<AttachmentItem>();
            if (allowsAttachments)
            {
                attachments = await db.IssueAttachments.AsNoTracking()
                    .Where(x => x.IssueId == i && x.Issues.ProjectId == p && !x.IsDeleted)
                    .OrderByDescending(x => x.IssueAttachmentId).Skip(skip).Take(20)
                    .Select(x => new AttachmentItem
                    {
                        Id = x.IssueAttachmentId,
                        FileName = x.OriginalFileName,
                        UserId = x.UploadedByUserId,
                        SizeBytes = x.FileSizeBytes,
                        Date = x.UploadedAt
                    }).ToListAsync();
            }
            return new CollaborationData
            {
                AllowsAttachments = allowsAttachments,
                Attachments = attachments,
                Comments = comments.Select(x => new CollaborationItem { Id = x.IssueCommentId, Text = x.Content, UserId = x.AuthorUserId, Date = x.CreatedAt, Version = Convert.ToBase64String(x.RowVersion) }).ToList(),
                Labels = labels.Select(x => new CollaborationItem { Id = x.LabelId, Text = x.Name, Selected = assigned.Contains(x.LabelId) }).ToList(),
                Watchers = watchers.Select(x => new CollaborationItem { Id = x.IssueWatcherId, UserId = x.UserId, Date = x.CreatedAt }).ToList(),
                WorkLogs = logs.Select(x => new CollaborationItem { Id = x.IssueWorkLogId, UserId = x.UserId, Text = x.Description, Date = x.WorkDate, Minutes = x.TimeSpentMinutes }).ToList(),
                Following = await db.IssueWatchers.AnyAsync(x => x.IssueId == i && x.UserId == u)
            };
        }
        public async Task ChangeCommentAsync(long i, long id, string u, bool manage, string text, string version, bool delete)
        {
            var row = await db.IssueComments.SingleOrDefaultAsync(x => x.IssueId == i && x.IssueCommentId == id && !x.IsDeleted);
            if (row == null) throw new ArgumentException("Comentario inexistente.");
            if (row.AuthorUserId != u && !manage) throw new UnauthorizedAccessException();
            byte[] expected; try { expected = Convert.FromBase64String(version ?? ""); } catch (FormatException) { throw new ArgumentException("Versión inválida."); }
            if (!row.RowVersion.SequenceEqual(expected)) throw new ArgumentException("El comentario cambió. Recargue la página.");
            // La condición de versión también se comprueba en SQL para evitar una carrera.
            int count = await db.Database.ExecuteSqlCommandAsync(delete ?
                "UPDATE dbo.IssueComments SET IsDeleted=1, DeletedAt=SYSUTCDATETIME() WHERE IssueCommentId=@p0 AND IssueId=@p1 AND RowVersion=@p2 AND IsDeleted=0" :
                "UPDATE dbo.IssueComments SET Content=@p3, IsEdited=1, UpdatedAt=SYSUTCDATETIME() WHERE IssueCommentId=@p0 AND IssueId=@p1 AND RowVersion=@p2 AND IsDeleted=0", id, i, expected, (object)(text ?? ""));
            if (count != 1) throw new ArgumentException("El comentario cambió. Recargue la página.");
        }
        public async Task CreateLabelAsync(int p, string name)
        {
            if (await db.Labels.AnyAsync(x => x.ProjectId == p && x.Name == name)) throw new ArgumentException("La etiqueta ya existe.");
            db.Labels.Add(new Labels { ProjectId = p, Name = name, Color = "#3B82F6", IsActive = true, CreatedAt = DateTime.UtcNow }); await db.SaveChangesAsync();
        }
        public async Task AssignLabelAsync(int p, long i, int id, bool remove)
        {
            if (!await db.Labels.AnyAsync(x => x.ProjectId == p && x.LabelId == id && x.IsActive)) throw new ArgumentException("Etiqueta inválida.");
            var row = await db.IssueLabels.SingleOrDefaultAsync(x => x.ProjectId == p && x.IssueId == i && x.LabelId == id);
            if (remove && row != null) db.IssueLabels.Remove(row);
            if (!remove && row == null) db.IssueLabels.Add(new IssueLabels { ProjectId = p, IssueId = i, LabelId = id, AssignedAt = DateTime.UtcNow });
            await db.SaveChangesAsync();
        }
        public async Task FollowAsync(long i, string u, bool remove)
        {
            var row = await db.IssueWatchers.SingleOrDefaultAsync(x => x.IssueId == i && x.UserId == u);
            if (remove && row != null) db.IssueWatchers.Remove(row);
            if (!remove && row == null) db.IssueWatchers.Add(new IssueWatchers { IssueId = i, UserId = u, CreatedAt = DateTime.UtcNow });
            await db.SaveChangesAsync();
        }
        public async Task LogAsync(long i, string u, int minutes, string text, DateTime date)
        { db.IssueWorkLogs.Add(new IssueWorkLogs { IssueId = i, UserId = u, TimeSpentMinutes = minutes, Description = text, WorkDate = date, CreatedAt = DateTime.UtcNow }); await db.SaveChangesAsync(); }
        public Task<int> UnreadCountAsync(string userId)
        {
            return db.Notifications.CountAsync(n => n.UserId == userId && !n.IsRead);
        }

        public async Task<List<CollaborationItem>> NotificationsAsync(string u, int skip)
        {
            // Una fila adicional permite decidir si existe otra página.
            var rows = await db.Notifications.AsNoTracking()
                .Where(n => n.UserId == u).OrderByDescending(n => n.NotificationId)
                .Skip(skip).Take(21).ToListAsync();
            var ids = rows.Where(n => n.IssueId.HasValue)
                .Select(n => n.IssueId.Value).Distinct().ToList();
            var accessible = await (from i in db.Issues.AsNoTracking()
                                    join p in db.Projects on i.ProjectId equals p.ProjectId
                                    where ids.Contains(i.IssueId) && p.IsActive &&
                                        (p.OwnerUserId == u || db.ProjectMembers.Any(m => m.ProjectId == p.ProjectId &&
                                            m.UserId == u && (m.ProjectRole == "ADMIN" || m.ProjectRole == "MEMBER" || m.ProjectRole == "VIEWER")))
                                    select new { i.IssueId, i.ProjectId, i.IssueNumber, p.ProjectKey }).ToListAsync();

            return rows.Select(n =>
            {
                var issue = accessible.FirstOrDefault(i => i.IssueId == n.IssueId);
                var unavailable = n.IssueId.HasValue && issue == null;
                return new CollaborationItem
                {
                    Id = n.NotificationId,
                    Date = n.CreatedAt,
                    Selected = n.IsRead,
                    ProjectId = issue == null ? (int?)null : issue.ProjectId,
                    IssueId = issue == null ? (long?)null : issue.IssueId,
                    IssueKey = issue == null ? null : issue.ProjectKey + "-" + issue.IssueNumber,
                    NoticeTitle = unavailable ? "Tarea no disponible" : n.Title,
                    Text = unavailable ? "Ya no tenés acceso a esta tarea." :
                        (n.NotificationType == "ISSUE_COMMENTED" && issue != null
                            ? "Hay un nuevo comentario en " + issue.ProjectKey + "-" + issue.IssueNumber + "."
                            : n.Message)
                };
            }).ToList();
        }
        public async Task MarkReadAsync(string u, long id)
        {
            var row = await db.Notifications.SingleOrDefaultAsync(x => x.UserId == u && x.NotificationId == id);
            if (row == null) throw new ArgumentException("Notificación inexistente.");
            if (!row.IsRead) { row.IsRead = true; row.ReadAt = DateTime.UtcNow; await db.SaveChangesAsync(); }
        }
    }
}