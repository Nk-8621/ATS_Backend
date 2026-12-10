/* =====================================================================
   ATS Phase 1 - ATS score requests (10 Dec 2026)
   For a database created BEFORE this change. Safe to run more than once.
   (New databases already get this table from 01_create_schema.sql.)
   Adds dbo.AtsScoreRequests: the to-do list between the ATS and the
   Data Science scoring app. Nothing else is changed.
   ===================================================================== */
SET NOCOUNT ON;
GO
/* Runs in the CURRENT database. In SSMS, select your ATS database (e.g. ATS_Local_NK) first. */
IF DB_NAME() IN (N'master', N'model', N'msdb', N'tempdb')
BEGIN
    RAISERROR('Select your ATS database (e.g. ATS_Local_NK) before running this script. Nothing was changed.', 16, 1);
    SET NOEXEC ON;  -- skip the rest of the script
END;
GO
IF OBJECT_ID(N'dbo.AtsScoreRequests', N'U') IS NOT NULL
BEGIN
    PRINT 'dbo.AtsScoreRequests already exists. Nothing was changed.';
    SET NOEXEC ON;
END;
GO

/* ATS score requests: one row each time a recruiter / HR Manager clicks "Generate ATS score".
   The Data Science scoring app picks Pending rows, scores the resume against the JD and writes the result back.
   Status: Pending -> Processing -> Done | Failed. Only one open (Pending/Processing) request per application. */
CREATE TABLE dbo.AtsScoreRequests (
    RequestId         INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_AtsScoreRequests PRIMARY KEY,
    ApplicationId     INT              NOT NULL CONSTRAINT FK_AtsScore_Application REFERENCES dbo.CandidateApplications(ApplicationId),
    ResumeDocumentId  INT              NOT NULL CONSTRAINT FK_AtsScore_Resume REFERENCES dbo.Documents(DocumentId),
    JdUpdatedOn       DATETIME2(0)     NOT NULL,   -- JD's last change when requested; a later change marks the score outdated
    Status            VARCHAR(12)      NOT NULL CONSTRAINT DF_AtsScore_Status DEFAULT ('Pending')
                      CONSTRAINT CK_AtsScore_Status CHECK (Status IN ('Pending', 'Processing', 'Done', 'Failed')),
    Score             DECIMAL(5,2)     NULL CONSTRAINT CK_AtsScore_Score CHECK (Score BETWEEN 0 AND 100),
    MatchedSkills     NVARCHAR(2000)   NULL,       -- JSON array, e.g. ["SAP HCM","Payroll"]
    FailReason        NVARCHAR(500)    NULL,
    ClaimToken        UNIQUEIDENTIFIER NULL,       -- set when the scoring app picks the row (stops double pick-up)
    RequestedBy       INT              NOT NULL CONSTRAINT FK_AtsScore_RequestedBy REFERENCES dbo.Users(UserId),
    RequestedOn       DATETIME2(0)     NOT NULL CONSTRAINT DF_AtsScore_RequestedOn DEFAULT (SYSUTCDATETIME()),
    PickedOn          DATETIME2(0)     NULL,
    CompletedOn       DATETIME2(0)     NULL,
    CONSTRAINT CK_AtsScore_DoneHasScore CHECK (Status <> 'Done' OR Score IS NOT NULL)
);
GO
/* The rule "no resume is sent twice": at most one Pending/Processing request per application. */
CREATE UNIQUE INDEX UX_AtsScore_OneOpenPerApplication ON dbo.AtsScoreRequests (ApplicationId)
    WHERE Status IN ('Pending', 'Processing');
CREATE INDEX IX_AtsScore_Queue ON dbo.AtsScoreRequests (Status, RequestedOn);
CREATE INDEX IX_AtsScore_Application ON dbo.AtsScoreRequests (ApplicationId, RequestId);
GO

PRINT 'dbo.AtsScoreRequests created.';
GO

SET NOEXEC OFF;  -- re-enable execution for this session
GO
