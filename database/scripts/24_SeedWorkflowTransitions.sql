USE JiraCloneDB;
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

BEGIN TRY

    BEGIN TRANSACTION;

    -- ============================================
    -- 1. VALIDAR TABLAS NECESARIAS
    -- ============================================

    IF OBJECT_ID('dbo.Projects', 'U') IS NULL
        THROW 50100, 'No existe la tabla Projects.', 1;

    IF OBJECT_ID('dbo.WorkflowStatuses', 'U') IS NULL
        THROW 50101, 'No existe la tabla WorkflowStatuses.', 1;

    IF OBJECT_ID('dbo.WorkflowTransitions', 'U') IS NULL
        THROW 50102, 'No existe la tabla WorkflowTransitions.', 1;

    -- ============================================
    -- 2. OBTENER LOS ESTADOS EXISTENTES
    -- ============================================

    DECLARE @Pendiente INT;
    DECLARE @EnProgreso INT;
    DECLARE @EnRevision INT;
    DECLARE @Finalizada INT;

    SELECT @Pendiente = WorkflowStatusId
    FROM dbo.WorkflowStatuses
    WHERE Name = N'Pendiente'
      AND StatusCategory = 'TODO'
      AND IsActive = 1;

    SELECT @EnProgreso = WorkflowStatusId
    FROM dbo.WorkflowStatuses
    WHERE Name = N'En progreso'
      AND StatusCategory = 'IN_PROGRESS'
      AND IsActive = 1;

    SELECT @EnRevision = WorkflowStatusId
    FROM dbo.WorkflowStatuses
    WHERE Name = N'En revision'
      AND StatusCategory = 'IN_PROGRESS'
      AND IsActive = 1;

    SELECT @Finalizada = WorkflowStatusId
    FROM dbo.WorkflowStatuses
    WHERE Name = N'Finalizada'
      AND StatusCategory = 'DONE'
      AND IsActive = 1;

    -- ============================================
    -- 3. VALIDAR ESTADOS
    -- ============================================

    IF @Pendiente IS NULL
       OR @EnProgreso IS NULL
       OR @EnRevision IS NULL
       OR @Finalizada IS NULL
    BEGIN
        THROW 50103,
        'Faltan estados activos requeridos para el workflow.',
        1;
    END;

    -- ============================================
    -- 4. DEFINIR TRANSICIONES
    -- ============================================

    DECLARE @Transitions TABLE
    (
        FromStatusId INT NOT NULL,
        ToStatusId INT NOT NULL,
        Name NVARCHAR(100) NOT NULL,

        PRIMARY KEY (FromStatusId, ToStatusId)
    );

    INSERT INTO @Transitions
    (
        FromStatusId,
        ToStatusId,
        Name
    )
    VALUES
    (
        @Pendiente,
        @EnProgreso,
        N'Iniciar tarea'
    ),
    (
        @EnProgreso,
        @Pendiente,
        N'Devolver a pendiente'
    ),
    (
        @EnProgreso,
        @EnRevision,
        N'Enviar a revisión'
    ),
    (
        @EnRevision,
        @EnProgreso,
        N'Solicitar correcciones'
    ),
    (
        @EnRevision,
        @Finalizada,
        N'Aprobar y finalizar'
    ),
    (
        @Finalizada,
        @EnProgreso,
        N'Reabrir tarea'
    );

    -- ============================================
    -- 5. INSERTAR REGLAS FALTANTES
    -- ============================================

    INSERT INTO dbo.WorkflowTransitions
    (
        ProjectId,
        FromStatusId,
        ToStatusId,
        Name,
        IsActive
    )
    SELECT
        p.ProjectId,
        t.FromStatusId,
        t.ToStatusId,
        t.Name,
        1
    FROM dbo.Projects AS p
    CROSS JOIN @Transitions AS t
    WHERE p.IsActive = 1
      AND NOT EXISTS
      (
          SELECT 1
          FROM dbo.WorkflowTransitions AS wt
               WITH (UPDLOCK, HOLDLOCK)
          WHERE wt.ProjectId = p.ProjectId
            AND wt.FromStatusId = t.FromStatusId
            AND wt.ToStatusId = t.ToStatusId
      );

    DECLARE @Insertados INT = @@ROWCOUNT;

    COMMIT TRANSACTION;

    -- ============================================
    -- 6. RESULTADO DE EJECUCION
    -- ============================================

    SELECT
        @Insertados AS TransicionesInsertadas,
        N'Configuración completada correctamente'
            AS Resultado;

    -- ============================================
    -- 7. RESUMEN POR PROYECTO
    -- ============================================

    SELECT
        p.ProjectId,
        p.ProjectKey,
        p.Name AS Proyecto,
        COUNT(wt.WorkflowTransitionId)
            AS TotalTransiciones,
        SUM(
            CASE
                WHEN wt.IsActive = 1 THEN 1
                ELSE 0
            END
        ) AS TransicionesActivas
    FROM dbo.Projects AS p
    LEFT JOIN dbo.WorkflowTransitions AS wt
        ON wt.ProjectId = p.ProjectId
    WHERE p.IsActive = 1
    GROUP BY
        p.ProjectId,
        p.ProjectKey,
        p.Name
    ORDER BY p.ProjectId;

    -- ============================================
    -- 8. DETALLE DE TRANSICIONES
    -- ============================================

    SELECT
        wt.WorkflowTransitionId,
        p.ProjectId,
        p.ProjectKey,
        origen.Name AS EstadoOrigen,
        destino.Name AS EstadoDestino,
        wt.Name AS Accion,
        wt.IsActive
    FROM dbo.WorkflowTransitions AS wt
    INNER JOIN dbo.Projects AS p
        ON p.ProjectId = wt.ProjectId
    INNER JOIN dbo.WorkflowStatuses AS origen
        ON origen.WorkflowStatusId = wt.FromStatusId
    INNER JOIN dbo.WorkflowStatuses AS destino
        ON destino.WorkflowStatusId = wt.ToStatusId
    ORDER BY
        p.ProjectId,
        wt.FromStatusId,
        wt.ToStatusId;

END TRY

BEGIN CATCH

    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;

    THROW;

END CATCH;
GO