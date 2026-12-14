using System.Collections.Generic;
using System.Threading.Tasks;
using JiraClone_EF6.Domain.Models;
namespace JiraClone_EF6.Domain.Interfaces
{
    public interface ICollaborationRepository
    {
        Task<bool> BelongsAsync(int projectId, long issueId);
        Task<CollaborationData> ReadAsync(int projectId, long issueId, string userId, int skip);
        Task ChangeCommentAsync(long issueId, long id, string userId, bool manage, string text, string version, bool delete);
        Task CreateLabelAsync(int projectId, string name);
        Task AssignLabelAsync(int projectId, long issueId, int labelId, bool remove);
        Task FollowAsync(long issueId, string userId, bool remove);
        Task LogAsync(long issueId, string userId, int minutes, string text, System.DateTime date);
        Task<List<CollaborationItem>> NotificationsAsync(string userId, int skip);
        Task<int> UnreadCountAsync(string userId);
        Task MarkReadAsync(string userId, long id);
    }
}