/* =====================================================================
   ATS Phase 1 - rename stage 3 to "Interview Schedule" (ATS_Phase1_NK only)
   Run after 14. Safe to run more than once.
   Agreed 23 Dec: from Shortlisted the recruiter picks "Interview Schedule" (internal) or "Client Submitted"
   (client) without a date; Round 1 is booked from there. Only the display name of stage 3 changes;
   its id, order and every candidate row stay the same. Older history rows keep the old name.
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

UPDATE dbo.PipelineStages SET Name = N'Interview Schedule' WHERE StageId = 3 AND Name <> N'Interview Schedule';
GO

-- Check: stage 3 is named Interview Schedule.
SELECT StageId, Name, SortOrder FROM dbo.PipelineStages WHERE StageId = 3;
GO
SET NOEXEC OFF;
GO
