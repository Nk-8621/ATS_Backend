/* =====================================================================
   ATS Phase 1 - retire the "Schedule Interview" stage (ATS_Phase1_NK only)
   Run after 13. Safe to run more than once.
   Agreed 23 Dec: a shortlisted candidate goes straight to Interview Scheduled / Client Submitted when
   Round 1 / Client Round 1 is booked, so "Schedule Interview" (stage 2) is no longer used.
   This script moves the active candidates still at Schedule Interview back to Shortlisted and records
   the change in the stage history (changed by the HR Manager). The stage row itself is kept in
   dbo.PipelineStages, because older history rows refer to it; the app simply no longer offers it.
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
DECLARE @moved TABLE (ApplicationId INT PRIMARY KEY);

UPDATE dbo.CandidateApplications
   SET StageId = 1, ModifiedBy = @hr, ModifiedOn = SYSUTCDATETIME()
OUTPUT inserted.ApplicationId INTO @moved
 WHERE StageId = 2;

INSERT INTO dbo.StatusHistory (ApplicationId, FieldName, OldValue, NewValue, ActionDate, ChangedBy)
SELECT ApplicationId, 'Stage', N'Schedule Interview', N'Shortlisted', CAST(GETDATE() AS DATE), @hr FROM @moved;

SELECT COUNT(*) AS CandidatesMovedToShortlisted FROM @moved;

COMMIT TRANSACTION;
GO

-- Check: nobody is left at Schedule Interview.
SELECT COUNT(*) AS StillAtScheduleInterview FROM dbo.CandidateApplications WHERE StageId = 2;
GO
SET NOEXEC OFF;
GO
