USE JiraCloneDB;
GO
-- JC-010C. Ejecutar después del script 25. No procesa filas anteriores.
-- JC-010A inserta todos los campos de una edición en una sola sentencia.
CREATE OR ALTER TRIGGER dbo.trg_IssueHistory_Notify
ON dbo.IssueHistory
AFTER INSERT
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM inserted) RETURN;

    ;WITH Cambios AS
    (
        SELECT h.IssueId, h.ChangedByUserId,
            MAX(CASE WHEN h.FieldName = N'AssigneeUserId' THEN 1 ELSE 0 END) AS Reasignada,
            MAX(CASE WHEN h.FieldName = N'WorkflowStatusId' THEN 1 ELSE 0 END) AS CambioEstado,
            COUNT(*) AS Campos,
            MAX(CASE h.FieldName
                WHEN N'Title' THEN N'el título'
                WHEN N'Description' THEN N'la descripción'
                WHEN N'IssueTypeId' THEN N'el tipo de tarea'
                WHEN N'IssuePriorityId' THEN N'la prioridad'
                WHEN N'AssigneeUserId' THEN N'la asignación'
                WHEN N'DueDate' THEN N'la fecha de vencimiento'
            END) AS Campo
        FROM inserted AS h
        WHERE h.FieldName IN (N'Title', N'Description', N'IssueTypeId',
            N'IssuePriorityId', N'AssigneeUserId', N'DueDate', N'WorkflowStatusId')
        GROUP BY h.IssueId, h.ChangedByUserId
    ),
    Destinos AS
    (
        SELECT c.*, w.UserId FROM Cambios c
        JOIN dbo.IssueWatchers w ON w.IssueId = c.IssueId
        UNION
        SELECT c.*, i.AssigneeUserId FROM Cambios c
        JOIN dbo.Issues i ON i.IssueId = c.IssueId
        WHERE c.Reasignada = 1 AND i.AssigneeUserId IS NOT NULL
    )
    INSERT dbo.Notifications (UserId, IssueId, NotificationType, Title, Message, IsRead, CreatedAt)
    SELECT d.UserId, i.IssueId,
        CASE WHEN d.Reasignada = 1 AND i.AssigneeUserId = d.UserId THEN N'ISSUE_ASSIGNED'
             WHEN d.CambioEstado = 1 THEN N'ISSUE_STATUS_CHANGED'
             ELSE N'ISSUE_UPDATED' END,
        CONCAT(p.ProjectKey, N'-', i.IssueNumber),
        CASE WHEN d.Reasignada = 1 AND i.AssigneeUserId = d.UserId
                 THEN N'Se te asignó esta tarea.'
             WHEN d.CambioEstado = 1 THEN CONCAT(N'El estado cambió a ', s.Name, N'.')
             WHEN d.Campos = 1 THEN CONCAT(N'Se actualizó ', d.Campo, N'.')
             ELSE CONCAT(N'Se actualizaron ', d.Campos, N' campos de la tarea.') END,
        0, SYSUTCDATETIME()
    FROM Destinos d
    JOIN dbo.Issues i ON i.IssueId = d.IssueId
    JOIN dbo.Projects p ON p.ProjectId = i.ProjectId AND p.IsActive = 1
    JOIN dbo.WorkflowStatuses s ON s.WorkflowStatusId = i.WorkflowStatusId
    WHERE d.UserId <> d.ChangedByUserId
      AND (p.OwnerUserId = d.UserId OR EXISTS
          (SELECT 1 FROM dbo.ProjectMembers m
           WHERE m.ProjectId = p.ProjectId AND m.UserId = d.UserId
             AND m.ProjectRole IN (N'ADMIN', N'MEMBER', N'VIEWER')));
END;
GO
SELECT name, is_disabled FROM sys.triggers
WHERE object_id = OBJECT_ID(N'dbo.trg_IssueHistory_Notify');
GO
