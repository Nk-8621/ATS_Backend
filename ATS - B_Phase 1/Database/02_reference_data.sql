/* =====================================================================
   ATS Phase 1 - Reference (lookup) data
   Required in EVERY environment, including production.
   IDs are fixed: application code and check constraints rely on them.
   ===================================================================== */
SET NOCOUNT ON;
GO
/* Runs in the CURRENT database. In SSMS, select your ATS database (e.g. ATS_Local_NK)
   in the database dropdown first, or use: sqlcmd -d ATS_Local_NK ... */
IF DB_NAME() IN (N'master', N'model', N'msdb', N'tempdb')
BEGIN
    RAISERROR('Select your ATS database (e.g. ATS_Local_NK) before running this script. Nothing was changed.', 16, 1);
    SET NOEXEC ON;  -- skip the rest of the script
END;
GO
INSERT INTO dbo.Roles (RoleId, RoleCode, RoleName) VALUES
    (1, 'RECRUITER',  N'Recruiter'),
    (2, 'HR_MANAGER', N'HR Manager');

INSERT INTO dbo.CallStatuses (CallStatusId, Name, CountsAsCalled, CountsAsConnected, SortOrder) VALUES
    (1, N'Not called',     0, 0, 1),
    (2, N'Connected',      1, 1, 2),
    (3, N'Not reachable',  1, 0, 3),
    (4, N'Call back',      1, 0, 4),
    (5, N'Interested',     1, 1, 5),
    (6, N'Not interested', 1, 0, 6);

INSERT INTO dbo.ScreeningStatuses (ScreeningStatusId, Name, SortOrder) VALUES
    (1, N'Pending',     1),
    (2, N'Shortlisted', 2),
    (3, N'Rejected',    3);

INSERT INTO dbo.PipelineStages (StageId, Name, SortOrder, IsInterviewRound, IsTerminal) VALUES
    (1,  N'Shortlisted',         1,  0, 0),
    (2,  N'Schedule Interview',  2,  0, 0),
    (3,  N'Interview Scheduled', 3,  0, 0),
    (4,  N'Round 1',             4,  1, 0),
    (5,  N'Round 2',             5,  1, 0),
    (6,  N'HR Round',            6,  1, 0),
    (7,  N'Selected',            7,  0, 0),
    (8,  N'Offered',             8,  0, 0),
    (9,  N'Joined',              9,  0, 1),
    (10, N'Rejected',            10, 0, 1);

INSERT INTO dbo.CandidateSources (SourceId, Name, SortOrder) VALUES
    (1, N'Manual upload', 1),
    (2, N'Naukri',        2),
    (3, N'LinkedIn',      3),
    (4, N'Referral',      4),
    (5, N'Walk-in',       5),
    (6, N'Other',         6),
    (7, N'CSV upload',    7);

INSERT INTO dbo.JobPortals (PortalId, Name, SortOrder) VALUES
    (1, N'Naukri',   1),
    (2, N'LinkedIn', 2),
    (3, N'Indeed',   3);
GO

PRINT 'Reference data loaded.';
GO

SET NOEXEC OFF;  -- re-enable execution for this session
GO
