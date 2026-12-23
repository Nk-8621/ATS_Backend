/* =====================================================================
   ATS Phase 1 - clean up what script 17 left as "Needs your decision" (ATS_Phase1_NK only)
   Run after 18. Safe to run more than once. Agreed 23 Dec:
     1. Cancel interviews still open (Scheduled / Held, no scorecards) for a candidate who is already past
        that round or Rejected - old test-run leftovers that would still show on the Interviews calendar
        and in panel members' pending feedback. Reason "Data clean-up", recorded in the interview history.
     2. Ishita Banerjee (REQ-107, an in-house requisition) back from Client Submitted to Shortlisted,
        recorded in the stage history.
   Changed by the HR Manager. Nothing else is touched (the old test candidates keep their stages).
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

BEGIN TRANSACTION;

DECLARE @hr INT = (SELECT TOP (1) UserId FROM dbo.Users WHERE RoleId = 2 AND IsActive = 1 ORDER BY UserId);

-- 1. Open interviews behind the candidate's stage, or for a Rejected candidate
DECLARE @cancelled TABLE (InterviewId INT PRIMARY KEY);

UPDATE i
   SET Status = 'Cancelled', CancelReason = N'Data clean-up', CancelledOn = SYSUTCDATETIME(), CancelledBy = @hr,
       ModifiedBy = @hr, ModifiedOn = SYSUTCDATETIME()
OUTPUT inserted.InterviewId INTO @cancelled
  FROM dbo.Interviews i
  JOIN dbo.PipelineStages rs         ON rs.StageId = i.StageId
  JOIN dbo.CandidateApplications a   ON a.ApplicationId = i.ApplicationId
  JOIN dbo.PipelineStages cs         ON cs.StageId = a.StageId
 WHERE a.IsActive = 1
   AND i.Status IN ('Scheduled', 'Held')
   AND (a.StageId = 10 OR rs.SortOrder < cs.SortOrder)
   AND NOT EXISTS (SELECT 1 FROM dbo.InterviewScorecards sc WHERE sc.InterviewId = i.InterviewId);

INSERT INTO dbo.InterviewEvents (InterviewId, EventType, Details, CreatedBy)
SELECT InterviewId, 'Cancelled', N'Cancelled · Data clean-up', @hr FROM @cancelled;

SELECT c.FullName AS Candidate, r.ReqCode AS Requisition, rs.Name AS Round, FORMAT(i.ScheduledAt, 'dd MMM yyyy HH:mm') AS WasAt,
       N'Interview cancelled' AS Done
  FROM @cancelled x
  JOIN dbo.Interviews i            ON i.InterviewId = x.InterviewId
  JOIN dbo.PipelineStages rs       ON rs.StageId = i.StageId
  JOIN dbo.CandidateApplications a ON a.ApplicationId = i.ApplicationId
  JOIN dbo.Candidates c            ON c.CandidateId = a.CandidateId
  JOIN dbo.Requisitions r          ON r.RequisitionId = a.RequisitionId;

-- 2. Ishita Banerjee: Client Submitted -> Shortlisted (only if still at Client Submitted with no client)
DECLARE @moved TABLE (ApplicationId INT PRIMARY KEY);

UPDATE a
   SET StageId = 1, ModifiedBy = @hr, ModifiedOn = SYSUTCDATETIME()
OUTPUT inserted.ApplicationId INTO @moved
  FROM dbo.CandidateApplications a
  JOIN dbo.Candidates c   ON c.CandidateId = a.CandidateId
  JOIN dbo.Requisitions r ON r.RequisitionId = a.RequisitionId
 WHERE a.ApplicationId = 44 AND c.FullName = N'Ishita Banerjee' AND r.ReqCode = N'REQ-107'
   AND a.StageId = 11 AND NULLIF(LTRIM(RTRIM(a.SubmittedToClient)), N'') IS NULL;

INSERT INTO dbo.StatusHistory (ApplicationId, FieldName, OldValue, NewValue, ActionDate, ChangedBy)
SELECT ApplicationId, 'Stage', N'Client Submitted', N'Shortlisted', CAST(GETDATE() AS DATE), @hr FROM @moved;

SELECT COUNT(*) AS IshitaMovedToShortlisted FROM @moved;

COMMIT TRANSACTION;
GO
SET NOEXEC OFF;
GO
-- Run 17 again: only the old test candidates' "Client stage without client name" and
-- "Selected or later without HR Round" rows should be left (closed test requisitions, left as they are).
