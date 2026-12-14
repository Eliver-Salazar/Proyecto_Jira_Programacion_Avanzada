using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using JiraClone_EF6.Application.Interfaces;
using JiraClone_EF6.Domain.Interfaces;
using JiraClone_EF6.Domain.Models;
namespace JiraClone_EF6.Application.Services
{
    public sealed class CollaborationService
    {
        private readonly ICollaborationRepository repo;
        private readonly IProjectAccessService access;
        public CollaborationService(ICollaborationRepository repo, IProjectAccessService access)
        { this.repo = repo; this.access = access; }
        private async Task Check(int p, long i, string u, bool write)
        {
            if (string.IsNullOrWhiteSpace(u) || !(write ? await access.CanWriteAsync(p, u) : await access.CanViewAsync(p, u)))
                throw new UnauthorizedAccessException();
            if (!await repo.BelongsAsync(p, i)) throw new ArgumentException("Tarea inválida.");
        }
        private static int Skip(int page) { if (page < 1 || page > 100000) throw new ArgumentException("Página inválida."); return (page - 1) * 20; }
        public async Task<CollaborationData> Read(int p, long i, string u, int page)
        {
            await Check(p, i, u, false);
            var data = await repo.ReadAsync(p, i, u, Skip(page));
            data.CanWrite = await access.CanWriteAsync(p, u); data.CanManage = await access.CanManageAsync(p, u); return data;
        }
        public async Task Comment(int p, long i, string u, long id, string content, string version, bool delete)
        {
            await Check(p, i, u, true);
            if (!delete && (string.IsNullOrWhiteSpace(content) || content.Length > 10000)) throw new ArgumentException("Comentario inválido.");
            await repo.ChangeCommentAsync(i, id, u, await access.CanManageAsync(p, u), content, version, delete);
        }
        public async Task Label(int p, long i, string u, string name)
        {
            await Check(p, i, u, true);
            if (!await access.CanManageAsync(p, u)) throw new UnauthorizedAccessException();
            if (string.IsNullOrWhiteSpace(name) || name.Length > 100) throw new ArgumentException("Etiqueta inválida.");
            await repo.CreateLabelAsync(p, name.Trim());
        }
        public async Task Assign(int p, long i, string u, int id, bool remove) { await Check(p, i, u, true); await repo.AssignLabelAsync(p, i, id, remove); }
        public async Task Follow(int p, long i, string u, bool remove) { await Check(p, i, u, true); await repo.FollowAsync(i, u, remove); }
        public async Task Log(int p, long i, string u, int minutes, string content, DateTime date)
        {
            await Check(p, i, u, true);
            if (minutes < 1 || minutes > 1440 || date.Date > DateTime.UtcNow.Date || date.Year < 1900 || (content != null && content.Length > 2000)) throw new ArgumentException("Registro de tiempo inválido.");
            await repo.LogAsync(i, u, minutes, content, date.Date);
        }
        public Task<List<CollaborationItem>> Notifications(string u, int page) { return repo.NotificationsAsync(u, Skip(page)); }
        public Task<int> UnreadCountAsync(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId)) throw new UnauthorizedAccessException();
            return repo.UnreadCountAsync(userId);
        }
        public Task MarkRead(string u, long id) { return repo.MarkReadAsync(u, id); }
    }
}