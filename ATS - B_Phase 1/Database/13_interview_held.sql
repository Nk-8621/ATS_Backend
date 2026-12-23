/* =====================================================================
   ATS Phase 1 - interview status "Held" (ATS_Phase1_NK only)
   Run after 12. Safe to run more than once.
   After the interview time, the recruiter or HR Manager records what happened: Interview held,
   Rescheduled, Cancelled or No-show. Feedback (scorecards) can be added only once the interview is
   recorded as held. This needs one new value, 'Held', in three places on the interview tables:
     dbo.Interviews       CK_Interviews_Status   ('Scheduled', 'Held', 'Completed', 'Cancelled', 'NoShow')
     dbo.Interviews       UX_Interviews_ActiveRound  a held interview still counts as the active round
     dbo.InterviewEvents  CK_Events_Type         adds 'Held' to the interview history
   The old check constraints and the filtered index are dropped and created again with 'Held' added.
   No rows are changed or removed.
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

-- Interview status: add 'Held' (only if it is not allowed yet).
IF EXISTS (SELECT 1 FROM sys.check_constraints
           WHERE name = N'CK_Interviews_Status' AND parent_object_id = OBJECT_ID(N'dbo.Interviews')
             AND definition NOT LIKE N'%Held%')
    ALTER TABLE dbo.Interviews DROP CONSTRAINT CK_Interviews_Status;

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Interviews_Status' AND parent_object_id = OBJECT_ID(N'dbo.Interviews'))
    ALTER TABLE dbo.Interviews WITH CHECK ADD CONSTRAINT CK_Interviews_Status
        CHECK (Status IN ('Scheduled', 'Held', 'Completed', 'Cancelled', 'NoShow'));

-- One active interview per round: a held interview is active too.
IF EXISTS (SELECT 1 FROM sys.indexes
           WHERE name = N'UX_Interviews_ActiveRound' AND object_id = OBJECT_ID(N'dbo.Interviews')
             AND filter_definition NOT LIKE N'%Held%')
    DROP INDEX UX_Interviews_ActiveRound ON dbo.Interviews;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Interviews_ActiveRound' AND object_id = OBJECT_ID(N'dbo.Interviews'))
    CREATE UNIQUE INDEX UX_Interviews_ActiveRound ON dbo.Interviews (ApplicationId, StageId)
        WHERE Status IN ('Scheduled', 'Held', 'Completed');

-- Interview history: add the 'Held' event.
IF EXISTS (SELECT 1 FROM sys.check_constraints
           WHERE name = N'CK_Events_Type' AND parent_object_id = OBJECT_ID(N'dbo.InterviewEvents')
             AND definition NOT LIKE N'%Held%')
    ALTER TABLE dbo.InterviewEvents DROP CONSTRAINT CK_Events_Type;

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Events_Type' AND parent_object_id = OBJECT_ID(N'dbo.InterviewEvents'))
    ALTER TABLE dbo.InterviewEvents WITH CHECK ADD CONSTRAINT CK_Events_Type
        CHECK (EventType IN ('Scheduled', 'Rescheduled', 'Edited', 'Held', 'Cancelled', 'NoShow', 'Feedback'));

COMMIT TRANSACTION;
GO

-- Check: both constraints and the index now include 'Held'.
SELECT name, definition FROM sys.check_constraints WHERE name IN (N'CK_Interviews_Status', N'CK_Events_Type');
SELECT name, filter_definition FROM sys.indexes WHERE name = N'UX_Interviews_ActiveRound';
GO
SET NOEXEC OFF;
GO
