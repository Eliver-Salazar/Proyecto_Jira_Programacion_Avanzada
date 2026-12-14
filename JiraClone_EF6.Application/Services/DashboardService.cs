using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using JiraClone_EF6.Domain.Interfaces;

namespace JiraClone_EF6.Application.Services
{
    public interface IDashboardService
    {
        Task<DashboardDto> GetAsync(string userId);
    }

    public sealed class DashboardDto
    {
        public int Projects { get; set; }
        public int Total { get; set; }
        public int Todo { get; set; }
        public int InProgress { get; set; }
        public int Done { get; set; }
        public int Percent { get; set; }
        public List<KeyValuePair<string, int>> Priorities { get; set; }
        public List<DashboardChange> Recent { get; set; }
    }

    public sealed class DashboardService : IDashboardService
    {
        private readonly IDashboardRepository _repository;
        public DashboardService(IDashboardRepository repository) { _repository = repository; }

        public async Task<DashboardDto> GetAsync(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
                throw new ArgumentException("Usuario requerido.", nameof(userId));
            var data = await _repository.ReadAsync(userId);
            var groups = data.Groups;
            int total = groups.Sum(g => g.Amount);
            int done = groups.Where(g => g.Category == "DONE").Sum(g => g.Amount);
            foreach (var item in data.Recent)
            {
                switch (item.Field)
                {
                    case "Title": item.Field = "Título"; break;
                    case "Description": item.Field = "Descripción"; break;
                    case "IssueTypeId": item.Field = "Tipo"; break;
                    case "IssuePriorityId": item.Field = "Prioridad"; break;
                    case "AssigneeUserId": item.Field = "Responsable"; break;
                    case "WorkflowStatusId": item.Field = "Estado"; break;
                    case "DueDate": item.Field = "Vencimiento"; break;
                    default: item.Field = "Tarea"; break;
                }
            }
            return new DashboardDto
            {
                Projects = data.Projects,
                Total = total,
                Done = done,
                Todo = groups.Where(g => g.Category == "TODO").Sum(g => g.Amount),
                InProgress = groups.Where(g => g.Category == "IN_PROGRESS").Sum(g => g.Amount),
                Percent = total == 0 ? 0 : (int)(100m * done / total),
                Priorities = groups.Where(g => g.Category != "DONE")
                    .GroupBy(g => g.Priority ?? "Sin prioridad")
                    .Select(g => new KeyValuePair<string, int>(g.Key, g.Sum(x => x.Amount)))
                    .OrderByDescending(p => p.Value).ThenBy(p => p.Key).ToList(),
                Recent = data.Recent
            };
        }
    }
}