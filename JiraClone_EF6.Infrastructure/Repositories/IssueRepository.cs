using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Data.SqlClient;
using System.Linq;
using System.Threading.Tasks;
using JiraClone_EF6.Domain.Exceptions;
using JiraClone_EF6.Domain.Interfaces;
using JiraClone_EF6.Domain.Models;

namespace JiraClone_EF6.Infrastructure.Repositories
{
    /// <summary>
    /// Consulta tareas con EF6 e invoca los procedimientos de creación y
    /// cambio de estado. El contexto pertenece a la solicitud (Autofac).
    /// </summary>
    public sealed class IssueRepository : IIssueRepository
    {
        private readonly JiraCloneDBEntities1 _context;

        public IssueRepository(JiraCloneDBEntities1 context)
        {
            _context = context
                ?? throw new ArgumentNullException(nameof(context));
        }

        public async Task<List<IssueSummary>> GetByProjectAsync(
            int projectId, int skip, int take)
        {
            if (skip < 0 || take <= 0 || take > 101)
            {
                throw new ArgumentOutOfRangeException(nameof(take));
            }

            // Se filtra siempre por proyecto. OrderBy es obligatorio con Skip.
            var rows = await _context.Issues
                .AsNoTracking()
                .Where(i => i.ProjectId == projectId)
                .OrderByDescending(i => i.IssueNumber)
                .Skip(skip)
                .Take(take)
                .Select(i => new
                {
                    i.IssueId,
                    i.ProjectId,
                    i.Projects.ProjectKey,
                    i.IssueNumber,
                    i.Title,
                    i.IssueTypeId,
                    i.IssuePriorityId,
                    i.WorkflowStatusId,
                    i.AssigneeUserId
                })
                .ToListAsync();

            // La clave (APP-1) se arma en memoria; no existe como columna.
            return rows.Select(r => new IssueSummary
            {
                IssueId = r.IssueId,
                ProjectId = r.ProjectId,
                IssueKey = BuildKey(r.ProjectKey, r.IssueNumber),
                Title = r.Title,
                IssueTypeId = r.IssueTypeId,
                IssuePriorityId = r.IssuePriorityId,
                WorkflowStatusId = r.WorkflowStatusId,
                AssigneeUserId = r.AssigneeUserId
            }).ToList();
        }

        public async Task<IssueSummary> GetSummaryAsync(
            int projectId, long issueId)
        {
            // Filtrar por proyecto e id evita leer tareas de otro proyecto.
            var row = await _context.Issues
                .AsNoTracking()
                .Where(i => i.ProjectId == projectId && i.IssueId == issueId)
                .Select(i => new
                {
                    i.IssueId,
                    i.ProjectId,
                    i.Projects.ProjectKey,
                    i.IssueNumber,
                    i.Title,
                    i.IssueTypeId,
                    i.IssuePriorityId,
                    i.WorkflowStatusId,
                    i.AssigneeUserId
                })
                .SingleOrDefaultAsync();

            if (row == null)
            {
                return null;
            }

            return new IssueSummary
            {
                IssueId = row.IssueId,
                ProjectId = row.ProjectId,
                IssueKey = BuildKey(row.ProjectKey, row.IssueNumber),
                Title = row.Title,
                IssueTypeId = row.IssueTypeId,
                IssuePriorityId = row.IssuePriorityId,
                WorkflowStatusId = row.WorkflowStatusId,
                AssigneeUserId = row.AssigneeUserId
            };
        }

        public async Task<IssueDetails> GetDetailsAsync(
            int projectId, long issueId)
        {
            var row = await _context.Issues
                .AsNoTracking()
                .Where(i => i.ProjectId == projectId && i.IssueId == issueId)
                .Select(i => new
                {
                    i.IssueId,
                    i.ProjectId,
                    i.Projects.ProjectKey,
                    i.IssueNumber,
                    i.Title,
                    i.Description,
                    i.IssueTypeId,
                    IssueTypeName = i.IssueTypes.Name,
                    i.IssuePriorityId,
                    IssuePriorityName = i.IssuePriorities.Name,
                    i.WorkflowStatusId,
                    WorkflowStatusName = i.WorkflowStatuses.Name,
                    i.WorkflowStatuses.StatusCategory,
                    i.ReporterUserId,
                    i.AssigneeUserId,
                    i.DueDate,
                    i.CreatedAt,
                    i.UpdatedAt,
                    i.CompletedAt
                })
                .SingleOrDefaultAsync();

            if (row == null)
            {
                return null;
            }

            return new IssueDetails
            {
                IssueId = row.IssueId,
                ProjectId = row.ProjectId,
                IssueKey = BuildKey(row.ProjectKey, row.IssueNumber),
                Title = row.Title,
                Description = row.Description,
                IssueTypeId = row.IssueTypeId,
                IssueTypeName = row.IssueTypeName,
                IssuePriorityId = row.IssuePriorityId,
                IssuePriorityName = row.IssuePriorityName,
                WorkflowStatusId = row.WorkflowStatusId,
                WorkflowStatusName = row.WorkflowStatusName,
                StatusCategory = row.StatusCategory,
                ReporterUserId = row.ReporterUserId,
                AssigneeUserId = row.AssigneeUserId,
                DueDate = row.DueDate,
                CreatedAt = row.CreatedAt,
                UpdatedAt = row.UpdatedAt,
                CompletedAt = row.CompletedAt
            };
        }

        public Task<bool> IsIssueCreationAllowedAsync(int projectId)
        {
            // Sin registro de configuración se considera deshabilitado.
            return _context.ProjectSettings
                .AnyAsync(s => s.ProjectId == projectId
                               && s.AllowIssueCreation);
        }

        public async Task<long> CreateAsync(NewIssueData data)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            // Parámetros tipados con los mismos tamaños del procedimiento.
            var parameters = new[]
            {
                new SqlParameter("@ProjectId", SqlDbType.Int)
                    { Value = data.ProjectId },
                new SqlParameter("@IssueTypeId", SqlDbType.Int)
                    { Value = data.IssueTypeId },
                new SqlParameter("@IssuePriorityId", SqlDbType.Int)
                    { Value = data.IssuePriorityId },
                new SqlParameter("@WorkflowStatusId", SqlDbType.Int)
                    { Value = data.WorkflowStatusId },
                new SqlParameter("@Title", SqlDbType.NVarChar, 250)
                    { Value = data.Title },
                new SqlParameter("@Description", SqlDbType.NVarChar, -1)
                    { Value = (object)data.Description ?? DBNull.Value },
                new SqlParameter("@ReporterUserId", SqlDbType.NVarChar, 128)
                    { Value = data.ReporterUserId },
                new SqlParameter("@AssigneeUserId", SqlDbType.NVarChar, 128)
                    { Value = (object)data.AssigneeUserId ?? DBNull.Value },
                new SqlParameter("@DueDate", SqlDbType.Date)
                {
                    Value = data.DueDate.HasValue
                        ? (object)data.DueDate.Value.Date
                        : DBNull.Value
                }
            };

            try
            {
                // El procedimiento devuelve un conjunto con
                // IssueId, IssueKey y Title de la tarea creada.
                var rows = await _context.Database
                    .SqlQuery<CreatedIssueRow>(
                        "EXEC dbo.usp_CreateIssue "
                        + "@ProjectId = @ProjectId, "
                        + "@IssueTypeId = @IssueTypeId, "
                        + "@IssuePriorityId = @IssuePriorityId, "
                        + "@WorkflowStatusId = @WorkflowStatusId, "
                        + "@Title = @Title, "
                        + "@Description = @Description, "
                        + "@ReporterUserId = @ReporterUserId, "
                        + "@AssigneeUserId = @AssigneeUserId, "
                        + "@DueDate = @DueDate",
                        parameters)
                    .ToListAsync();

                if (rows.Count != 1)
                {
                    throw new InvalidOperationException(
                        "usp_CreateIssue no devolvió la tarea creada.");
                }

                return rows[0].IssueId;
            }
            catch (Exception exception)
            {
                var translated = TranslateSqlError(exception);

                if (translated != null)
                {
                    throw translated;
                }

                throw;
            }
        }

        public async Task ChangeStatusAsync(
            long issueId, int newStatusId, string changedByUserId)
        {
            var parameters = new[]
            {
                new SqlParameter("@IssueId", SqlDbType.BigInt)
                    { Value = issueId },
                new SqlParameter("@NewStatusId", SqlDbType.Int)
                    { Value = newStatusId },
                new SqlParameter("@ChangedByUserId", SqlDbType.NVarChar, 128)
                    { Value = changedByUserId }
            };

            try
            {
                // Se consume el conjunto de resultados para que el
                // procedimiento se ejecute por completo.
                await _context.Database
                    .SqlQuery<StatusChangedRow>(
                        "EXEC dbo.usp_ChangeIssueStatus "
                        + "@IssueId = @IssueId, "
                        + "@NewStatusId = @NewStatusId, "
                        + "@ChangedByUserId = @ChangedByUserId",
                        parameters)
                    .ToListAsync();
            }
            catch (Exception exception)
            {
                var translated = TranslateSqlError(exception);

                if (translated != null)
                {
                    throw translated;
                }

                throw;
            }
        }

        // El servicio entrega el identificador obtenido de Identity.
        public async Task<UpdateIssueData> GetForEditAsync(
            int projectId, long issueId, string actorUserId)
        {
            if (string.IsNullOrWhiteSpace(actorUserId))
                throw new UnauthorizedAccessException();

            return await _context.Issues.AsNoTracking()
                .Where(i => i.ProjectId == projectId && i.IssueId == issueId
                    && i.Projects.IsActive
                    && (i.Projects.OwnerUserId == actorUserId
                        || i.Projects.ProjectMembers.Any(m => m.UserId == actorUserId
                            && (m.ProjectRole == "ADMIN" || m.ProjectRole == "MEMBER"))))
                .Select(i => new UpdateIssueData
                {
                    ProjectId = i.ProjectId,
                    IssueId = i.IssueId,
                    Title = i.Title,
                    Description = i.Description,
                    IssueTypeId = i.IssueTypeId,
                    IssuePriorityId = i.IssuePriorityId,
                    AssigneeUserId = i.AssigneeUserId,
                    DueDate = i.DueDate,
                    RowVersion = i.RowVersion
                })
                .SingleOrDefaultAsync();
        }

        // El EDMX marca RowVersion como calculada. Compararla en el UPDATE
        // evita la ventana entre leer la versión y guardar los cambios.
        public async Task<bool> UpdateAsync(UpdateIssueData data)
        {
            if (data == null)
                throw new ArgumentNullException(nameof(data));
            if (string.IsNullOrWhiteSpace(data.UpdatedByUserId))
                throw new UnauthorizedAccessException();
            if (data.ProjectId <= 0 || data.IssueId <= 0)
                throw new IssueNotFoundException();
            if (data.RowVersion == null || data.RowVersion.Length != 8)
                throw new IssueRuleException("Volvé a abrir la tarea para obtener su versión actual.");

            var title = (data.Title ?? "").Trim();
            if (title.Length == 0 || title.Length > 250)
                throw new IssueRuleException("El título debe tener entre 1 y 250 caracteres.");
            var description = string.IsNullOrWhiteSpace(data.Description)
                ? null : data.Description.Trim();
            if (description != null && description.Length > 4000)
                throw new IssueRuleException("La descripción admite hasta 4000 caracteres.");
            var assignee = string.IsNullOrWhiteSpace(data.AssigneeUserId)
                ? null : data.AssigneeUserId.Trim();
            if (assignee != null && assignee.Length > 128)
                throw new IssueRuleException("El responsable no es válido.");

            using (var tx = _context.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                var actor = data.UpdatedByUserId;
                var allowed = await _context.Projects.AnyAsync(p =>
                    p.ProjectId == data.ProjectId && p.IsActive &&
                    (p.OwnerUserId == actor || p.ProjectMembers.Any(m =>
                        m.UserId == actor && (m.ProjectRole == "ADMIN" || m.ProjectRole == "MEMBER"))));
                if (!allowed)
                    throw new UnauthorizedAccessException();

                if (!await _context.IssueTypes.AnyAsync(t =>
                    t.IssueTypeId == data.IssueTypeId && t.IsActive))
                    throw new IssueRuleException("Seleccioná un tipo de tarea activo.");

                if (!await _context.IssuePriorities.AnyAsync(p =>
                    p.IssuePriorityId == data.IssuePriorityId && p.IsActive))
                    throw new IssueRuleException("Seleccioná una prioridad activa.");

                if (assignee != null && !await _context.ProjectMembers.AnyAsync(m =>
                    m.ProjectId == data.ProjectId && m.UserId == assignee))
                    throw new IssueRuleException("El responsable debe pertenecer al proyecto.");

                const string sql = @"
                    DECLARE @Changes TABLE (
                        OldTitle nvarchar(max), NewTitle nvarchar(max),
                        OldDescription nvarchar(max), NewDescription nvarchar(max),
                        OldIssueTypeId nvarchar(max), NewIssueTypeId nvarchar(max),
                        OldIssuePriorityId nvarchar(max), NewIssuePriorityId nvarchar(max),
                        OldAssigneeUserId nvarchar(max), NewAssigneeUserId nvarchar(max),
                        OldDueDate nvarchar(max), NewDueDate nvarchar(max)
                    );

                    UPDATE dbo.Issues
                    SET Title = @Title, Description = @Description,
                        IssueTypeId = @TypeId, IssuePriorityId = @PriorityId,
                        AssigneeUserId = @Assignee, DueDate = @DueDate,
                        UpdatedAt = SYSUTCDATETIME()
                    OUTPUT
                        CONVERT(nvarchar(max), deleted.Title), CONVERT(nvarchar(max), inserted.Title),
                        CONVERT(nvarchar(max), deleted.Description), CONVERT(nvarchar(max), inserted.Description),
                        CONVERT(nvarchar(max), deleted.IssueTypeId), CONVERT(nvarchar(max), inserted.IssueTypeId),
                        CONVERT(nvarchar(max), deleted.IssuePriorityId), CONVERT(nvarchar(max), inserted.IssuePriorityId),
                        CONVERT(nvarchar(max), deleted.AssigneeUserId), CONVERT(nvarchar(max), inserted.AssigneeUserId),
                        CONVERT(nvarchar(max), deleted.DueDate, 23), CONVERT(nvarchar(max), inserted.DueDate, 23)
                    INTO @Changes
                    WHERE ProjectId = @ProjectId AND IssueId = @IssueId
                      AND RowVersion = @OriginalVersion;
                    DECLARE @Affected int = @@ROWCOUNT;

                    INSERT INTO dbo.IssueHistory
                        (IssueId, ChangedByUserId, FieldName, OldValue, NewValue, ChangedAt)
                    SELECT @IssueId, @Actor, v.FieldName, v.OldValue, v.NewValue, SYSUTCDATETIME()
                    FROM @Changes AS c
                    CROSS APPLY (VALUES
                        (N'Title', c.OldTitle, c.NewTitle),
                        (N'Description', c.OldDescription, c.NewDescription),
                        (N'IssueTypeId', c.OldIssueTypeId, c.NewIssueTypeId),
                        (N'IssuePriorityId', c.OldIssuePriorityId, c.NewIssuePriorityId),
                        (N'AssigneeUserId', c.OldAssigneeUserId, c.NewAssigneeUserId),
                        (N'DueDate', c.OldDueDate, c.NewDueDate)
                    ) AS v(FieldName, OldValue, NewValue)
                    WHERE (v.OldValue IS NULL AND v.NewValue IS NOT NULL)
                       OR (v.OldValue IS NOT NULL AND v.NewValue IS NULL)
                       OR DATALENGTH(v.OldValue) <> DATALENGTH(v.NewValue)
                       OR v.OldValue COLLATE Latin1_General_100_BIN2 <> v.NewValue COLLATE Latin1_General_100_BIN2;

                    SELECT @Affected;";

                var rows = await _context.Database.SqlQuery<int>(sql,
                    new SqlParameter("@Actor", SqlDbType.NVarChar, 128) { Value = actor },
                    new SqlParameter("@Title", SqlDbType.NVarChar, 250) { Value = title },
                    new SqlParameter("@Description", SqlDbType.NVarChar, -1)
                    { Value = (object)description ?? DBNull.Value },
                    new SqlParameter("@TypeId", SqlDbType.Int) { Value = data.IssueTypeId },
                    new SqlParameter("@PriorityId", SqlDbType.Int) { Value = data.IssuePriorityId },
                    new SqlParameter("@Assignee", SqlDbType.NVarChar, 128)
                    { Value = (object)assignee ?? DBNull.Value },
                    new SqlParameter("@DueDate", SqlDbType.Date)
                    { Value = (object)data.DueDate ?? DBNull.Value },
                    new SqlParameter("@ProjectId", SqlDbType.Int) { Value = data.ProjectId },
                    new SqlParameter("@IssueId", SqlDbType.BigInt) { Value = data.IssueId },
                    new SqlParameter("@OriginalVersion", SqlDbType.Binary, 8)
                    { Value = data.RowVersion }).SingleAsync();

                if (rows == 0)
                {
                    if (!await _context.Issues.AnyAsync(i =>
                        i.ProjectId == data.ProjectId && i.IssueId == data.IssueId))
                        throw new IssueNotFoundException();

                    return false;
                }

                tx.Commit();
                return true;
            }
        }

        private static string BuildKey(string projectKey, int issueNumber)
        {
            return projectKey + "-" + issueNumber;
        }

        /// <summary>
        /// Convierte los THROW de los procedimientos en excepciones de
        /// dominio con mensajes para el usuario. Otros errores se conservan.
        /// </summary>
        private static Exception TranslateSqlError(Exception exception)
        {
            for (var current = exception;
                 current != null;
                 current = current.InnerException)
            {
                var sqlException = current as SqlException;

                if (sqlException == null)
                {
                    continue;
                }

                switch (sqlException.Number)
                {
                    case 50020:
                    case 50041:
                        return new IssueRuleException(
                            "El proyecto no existe o está inactivo.",
                            sqlException);
                    case 50021:
                        return new UnauthorizedAccessException(
                            "Su usuario no está registrado como miembro "
                            + "del proyecto.", sqlException);
                    case 50022:
                        return new IssueRuleException(
                            "El responsable seleccionado no pertenece "
                            + "al proyecto.", sqlException);
                    case 50040:
                        return new IssueNotFoundException(sqlException);
                    case 50042:
                        return new UnauthorizedAccessException(
                            "No tiene permiso para cambiar el estado.",
                            sqlException);
                    case 50043:
                        return new IssueRuleException(
                            "La tarea ya tiene ese estado.", sqlException);
                    case 50044:
                        return new IssueRuleException(
                            "La transición desde el estado actual al "
                            + "seleccionado no está permitida.",
                            sqlException);
                    case 547:
                        // Conflicto de FK/CHECK: algún catálogo no es válido.
                        return new IssueRuleException(
                            "Uno de los valores seleccionados no es válido.",
                            sqlException);
                }
            }

            return null;
        }

        public Task<List<IssueHistoryRow>> GetHistoryAsync(
            int projectId, long issueId, string userId, int skip, int take)
        {
            const string sql = @"
;WITH Historial AS (
    SELECT h.IssueHistoryId, h.ChangedByUserId, h.FieldName, h.OldValue, h.NewValue, h.ChangedAt
    FROM dbo.IssueHistory h
    JOIN dbo.Issues i ON i.IssueId = h.IssueId
    JOIN dbo.Projects p ON p.ProjectId = i.ProjectId
    WHERE h.IssueId = @issue AND i.ProjectId = @project AND p.IsActive = 1
      AND (p.OwnerUserId = @actor OR EXISTS (
          SELECT 1 FROM dbo.ProjectMembers pm
          WHERE pm.ProjectId = p.ProjectId AND pm.UserId = @actor
            AND pm.ProjectRole IN ('ADMIN','MEMBER','VIEWER')))
    ORDER BY h.ChangedAt DESC, h.IssueHistoryId DESC
    OFFSET @skip ROWS FETCH NEXT @take ROWS ONLY
)
SELECT h.IssueHistoryId, h.ChangedAt, h.FieldName,
       COALESCE(a.UserName, N'Usuario no disponible') AS ActorName,
       CASE h.FieldName
         WHEN N'IssueTypeId' THEN CASE WHEN h.OldValue IS NULL THEN NULL ELSE COALESCE(OldIssueTypes.Name, N'No disponible') END
         WHEN N'IssuePriorityId' THEN CASE WHEN h.OldValue IS NULL THEN NULL ELSE COALESCE(OldIssuePriorities.Name, N'No disponible') END
         WHEN N'WorkflowStatusId' THEN CASE WHEN h.OldValue IS NULL THEN NULL ELSE COALESCE(OldWorkflowStatuses.Name, N'No disponible') END
         WHEN N'AssigneeUserId' THEN CASE WHEN h.OldValue IS NULL THEN NULL ELSE COALESCE(OldAspNetUsers.UserName, N'No disponible') END
         ELSE h.OldValue END AS OldValue,
       CASE h.FieldName
         WHEN N'IssueTypeId' THEN CASE WHEN h.NewValue IS NULL THEN NULL ELSE COALESCE(NewIssueTypes.Name, N'No disponible') END
         WHEN N'IssuePriorityId' THEN CASE WHEN h.NewValue IS NULL THEN NULL ELSE COALESCE(NewIssuePriorities.Name, N'No disponible') END
         WHEN N'WorkflowStatusId' THEN CASE WHEN h.NewValue IS NULL THEN NULL ELSE COALESCE(NewWorkflowStatuses.Name, N'No disponible') END
         WHEN N'AssigneeUserId' THEN CASE WHEN h.NewValue IS NULL THEN NULL ELSE COALESCE(NewAspNetUsers.UserName, N'No disponible') END
         ELSE h.NewValue END AS NewValue
FROM Historial h
LEFT JOIN dbo.AspNetUsers a ON a.Id = h.ChangedByUserId
LEFT JOIN dbo.IssueTypes OldIssueTypes ON h.FieldName = N'IssueTypeId' AND OldIssueTypes.IssueTypeId = TRY_CONVERT(int, LEFT(h.OldValue, 20))
LEFT JOIN dbo.IssuePriorities OldIssuePriorities ON h.FieldName = N'IssuePriorityId' AND OldIssuePriorities.IssuePriorityId = TRY_CONVERT(int, LEFT(h.OldValue, 20))
LEFT JOIN dbo.WorkflowStatuses OldWorkflowStatuses ON h.FieldName = N'WorkflowStatusId' AND OldWorkflowStatuses.WorkflowStatusId = TRY_CONVERT(int, LEFT(h.OldValue, 20))
LEFT JOIN dbo.AspNetUsers OldAspNetUsers ON h.FieldName = N'AssigneeUserId' AND OldAspNetUsers.Id = h.OldValue
LEFT JOIN dbo.IssueTypes NewIssueTypes ON h.FieldName = N'IssueTypeId' AND NewIssueTypes.IssueTypeId = TRY_CONVERT(int, LEFT(h.NewValue, 20))
LEFT JOIN dbo.IssuePriorities NewIssuePriorities ON h.FieldName = N'IssuePriorityId' AND NewIssuePriorities.IssuePriorityId = TRY_CONVERT(int, LEFT(h.NewValue, 20))
LEFT JOIN dbo.WorkflowStatuses NewWorkflowStatuses ON h.FieldName = N'WorkflowStatusId' AND NewWorkflowStatuses.WorkflowStatusId = TRY_CONVERT(int, LEFT(h.NewValue, 20))
LEFT JOIN dbo.AspNetUsers NewAspNetUsers ON h.FieldName = N'AssigneeUserId' AND NewAspNetUsers.Id = h.NewValue
ORDER BY h.ChangedAt DESC, h.IssueHistoryId DESC;";
            return _context.Database.SqlQuery<IssueHistoryRow>(sql,
                new SqlParameter("@project", SqlDbType.Int) { Value = projectId },
                new SqlParameter("@issue", SqlDbType.BigInt) { Value = issueId },
                new SqlParameter("@actor", SqlDbType.NVarChar, 128) { Value = userId },
                new SqlParameter("@skip", SqlDbType.Int) { Value = skip },
                new SqlParameter("@take", SqlDbType.Int) { Value = take }).ToListAsync();
        }
    }

    // Columnas reales del SELECT final de dbo.usp_CreateIssue.
    internal sealed class CreatedIssueRow
    {
        public long IssueId { get; set; }
        public string IssueKey { get; set; }
        public string Title { get; set; }
    }

    // Columnas reales del SELECT final de dbo.usp_ChangeIssueStatus.
    internal sealed class StatusChangedRow
    {
        public long IssueId { get; set; }
        public string Title { get; set; }
        public string CurrentStatus { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
    }
}