/* =====================================================================
   ATS Phase 1 - client stages (ATS_Phase1_NK only)
   Run after 11. Safe to run more than once.
   Adds three pipeline stages. Each one is an alternative to an existing stage and shares its step
   (same SortOrder), so a candidate goes through only one stage of each pair:
     11 Client Submitted   instead of  3 Interview Scheduled
     12 Client Round 1     instead of  4 Round 1
     13 Client Round 2     instead of  5 Round 2
   Client Round 1 and Client Round 2 are booked as interviews, so the check on dbo.Interviews.StageId
   (CK_Interviews_Round) is widened from (4, 5, 6) to (4, 5, 6, 12, 13): the old check is dropped and
   created again with the longer list. No existing rows are changed or removed.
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

IF NOT EXISTS (SELECT 1 FROM dbo.PipelineStages WHERE StageId = 11)
    INSERT INTO dbo.PipelineStages (StageId, Name, SortOrder, IsInterviewRound, IsTerminal) VALUES (11, N'Client Submitted', 3, 0, 0);
IF NOT EXISTS (SELECT 1 FROM dbo.PipelineStages WHERE StageId = 12)
    INSERT INTO dbo.PipelineStages (StageId, Name, SortOrder, IsInterviewRound, IsTerminal) VALUES (12, N'Client Round 1', 4, 1, 0);
IF NOT EXISTS (SELECT 1 FROM dbo.PipelineStages WHERE StageId = 13)
    INSERT INTO dbo.PipelineStages (StageId, Name, SortOrder, IsInterviewRound, IsTerminal) VALUES (13, N'Client Round 2', 5, 1, 0);

-- Drop the old round check only if it does not allow the client rounds yet.
IF EXISTS (SELECT 1 FROM sys.check_constraints
           WHERE name = N'CK_Interviews_Round' AND parent_object_id = OBJECT_ID(N'dbo.Interviews')
             AND definition NOT LIKE N'%12%')
    ALTER TABLE dbo.Interviews DROP CONSTRAINT CK_Interviews_Round;

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Interviews_Round' AND parent_object_id = OBJECT_ID(N'dbo.Interviews'))
    ALTER TABLE dbo.Interviews WITH CHECK ADD CONSTRAINT CK_Interviews_Round CHECK (StageId IN (4, 5, 6, 12, 13));

COMMIT TRANSACTION;
GO

-- Check: 13 stages in pipeline order, and the round check with 12 and 13 in it.
SELECT StageId, Name, SortOrder, IsInterviewRound, IsTerminal FROM dbo.PipelineStages ORDER BY SortOrder, StageId;
SELECT name, definition FROM sys.check_constraints WHERE name = N'CK_Interviews_Round';
GO
SET NOEXEC OFF;
GO
