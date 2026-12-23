/* =====================================================================
   ATS Phase 1 - correct pipeline data that breaks the agreed flow (ATS_Phase1_NK only)
   Run 17 first and read its list. Run after 16. Safe to run more than once.
   What this changes (only active candidates), every stage move recorded in the stage history
   as changed by the HR Manager:
     1. Behind a booked round -> moved to the furthest booked round
        (e.g. Interview Schedule with Round 1 booked -> Round 1).
     2. At a round stage that was never booked -> moved back to the last booked round before it,
        or to Interview Schedule (Client Submitted for client rounds) when none was booked.
     3. Client Submitted / client rounds with no client name -> the requisition's client name.
   What it does NOT change ("Needs your decision" in 17): Selected/Offered/Joined without HR Round,
   rounds still open, both round and client round booked, client stages with no client anywhere.
   ===================================================================== */
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO
IF DB_NAME() <> N'ATS_Phase1_NK'
BEGIN
    RAISERROR('Run this script in the ATS_Phase1_NK database. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END;
GO
IF COL_LENGTH('dbo.CandidateApplications', 'SubmittedToClient') IS NULL
BEGIN
    RAISERROR('Run 16_submitted_to_client.sql first. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END;
GO

BEGIN TRANSACTION;

DECLARE @hr INT = (SELECT TOP (1) UserId FROM dbo.Users WHERE RoleId = 2 AND IsActive = 1 ORDER BY UserId);
DECLARE @moves TABLE (ApplicationId INT PRIMARY KEY, OldStageId TINYINT, NewStageId TINYINT, Reason NVARCHAR(60));

-- 1. Behind a booked round: move forward to the furthest booked (Scheduled / Held / Completed) round.
INSERT INTO @moves (ApplicationId, OldStageId, NewStageId, Reason)
SELECT a.ApplicationId, a.StageId, t.StageId, N'Round already booked'
  FROM dbo.CandidateApplications a
  JOIN dbo.PipelineStages cs ON cs.StageId = a.StageId
 CROSS APPLY (SELECT TOP (1) i.StageId, s.SortOrder
                FROM dbo.Interviews i JOIN dbo.PipelineStages s ON s.StageId = i.StageId
               WHERE i.ApplicationId = a.ApplicationId AND i.Status IN ('Scheduled', 'Held', 'Completed')
               ORDER BY s.SortOrder DESC, i.ScheduledAt DESC) t
 WHERE a.IsActive = 1 AND a.StageId IN (1, 2, 3, 11, 4, 12, 5, 13) AND t.SortOrder > cs.SortOrder;

-- 2. At a round stage with no interview ever booked for it: back to the last booked round before it,
--    else Client Submitted (client track) or Interview Schedule.
INSERT INTO @moves (ApplicationId, OldStageId, NewStageId, Reason)
SELECT a.ApplicationId, a.StageId,
       COALESCE(t.StageId,
                CASE WHEN a.StageId IN (12, 13)
                       OR EXISTS (SELECT 1 FROM dbo.Interviews x WHERE x.ApplicationId = a.ApplicationId AND x.StageId IN (12, 13))
                     THEN 11 ELSE 3 END),
       N'Round never booked'
  FROM dbo.CandidateApplications a
  JOIN dbo.PipelineStages cs ON cs.StageId = a.StageId
 OUTER APPLY (SELECT TOP (1) i.StageId
                FROM dbo.Interviews i JOIN dbo.PipelineStages s ON s.StageId = i.StageId
               WHERE i.ApplicationId = a.ApplicationId AND i.Status IN ('Scheduled', 'Held', 'Completed')
                 AND s.SortOrder < cs.SortOrder
               ORDER BY s.SortOrder DESC, i.ScheduledAt DESC) t
 WHERE a.IsActive = 1 AND a.StageId IN (4, 12, 5, 13, 6)
   AND NOT EXISTS (SELECT 1 FROM dbo.Interviews i WHERE i.ApplicationId = a.ApplicationId AND i.StageId = a.StageId)
   AND NOT EXISTS (SELECT 1 FROM @moves m WHERE m.ApplicationId = a.ApplicationId);

UPDATE a
   SET StageId = m.NewStageId, ModifiedBy = @hr, ModifiedOn = SYSUTCDATETIME()
  FROM dbo.CandidateApplications a JOIN @moves m ON m.ApplicationId = a.ApplicationId;

INSERT INTO dbo.StatusHistory (ApplicationId, FieldName, OldValue, NewValue, ActionDate, ChangedBy)
SELECT m.ApplicationId, 'Stage', so.Name, sn.Name, CAST(GETDATE() AS DATE), @hr
  FROM @moves m
  JOIN dbo.PipelineStages so ON so.StageId = m.OldStageId
  JOIN dbo.PipelineStages sn ON sn.StageId = m.NewStageId;

-- 3. Client stages with no client name: take the requisition's client.
EXEC sp_executesql N'
    UPDATE a
       SET SubmittedToClient = r.ClientName, ModifiedBy = @hr, ModifiedOn = SYSUTCDATETIME()
    OUTPUT inserted.ApplicationId, inserted.SubmittedToClient
      FROM dbo.CandidateApplications a JOIN dbo.Requisitions r ON r.RequisitionId = a.RequisitionId
     WHERE a.IsActive = 1 AND a.StageId IN (11, 12, 13) AND r.ClientName IS NOT NULL
       AND NULLIF(LTRIM(RTRIM(a.SubmittedToClient)), N'''') IS NULL;', N'@hr INT', @hr = @hr;
-- (OUTPUT above returns the client names that were filled in.)

-- What was moved
SELECT c.FullName AS Candidate, r.ReqCode AS Requisition, so.Name AS FromStage, sn.Name AS ToStage, m.Reason
  FROM @moves m
  JOIN dbo.CandidateApplications a ON a.ApplicationId = m.ApplicationId
  JOIN dbo.Candidates c            ON c.CandidateId = a.CandidateId
  JOIN dbo.Requisitions r          ON r.RequisitionId = a.RequisitionId
  JOIN dbo.PipelineStages so       ON so.StageId = m.OldStageId
  JOIN dbo.PipelineStages sn       ON sn.StageId = m.NewStageId
 ORDER BY m.Reason, c.FullName;

COMMIT TRANSACTION;
GO
SET NOEXEC OFF;
GO
-- Run 17 again: only "Needs your decision" rows should be left.
