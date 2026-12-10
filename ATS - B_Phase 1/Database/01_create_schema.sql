/* =====================================================================
   ATS Phase 1 - Database schema
   Target : Microsoft SQL Server 2017 or later
   Run    : 01_create_schema.sql -> 02_reference_data.sql -> 03_sample_data.sql
   Note   : Re-runnable. Drops and recreates all ATS tables in the current database.
            Do NOT run against production after go-live.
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
/* ---------- Drop in reverse dependency order (re-run safety) ---------- */
DROP TABLE IF EXISTS dbo.AuditLog;
DROP TABLE IF EXISTS dbo.AtsScoreRequests;
DROP TABLE IF EXISTS dbo.KpiTargets;
DROP TABLE IF EXISTS dbo.StatusHistory;
DROP TABLE IF EXISTS dbo.ApplicationRemarks;
DROP TABLE IF EXISTS dbo.Interviews;
DROP TABLE IF EXISTS dbo.CandidateApplications;
DROP TABLE IF EXISTS dbo.Candidates;
DROP TABLE IF EXISTS dbo.RequisitionPostings;
DROP TABLE IF EXISTS dbo.JobDescriptions;
DROP TABLE IF EXISTS dbo.Documents;
DROP TABLE IF EXISTS dbo.Requisitions;
DROP TABLE IF EXISTS dbo.JobPortals;
DROP TABLE IF EXISTS dbo.CandidateSources;
DROP TABLE IF EXISTS dbo.PipelineStages;
DROP TABLE IF EXISTS dbo.ScreeningStatuses;
DROP TABLE IF EXISTS dbo.CallStatuses;
DROP TABLE IF EXISTS dbo.Users;
DROP TABLE IF EXISTS dbo.Roles;
DROP SEQUENCE IF EXISTS dbo.RequisitionCodeSeq;
GO

/* =====================================================================
   1. Security
   ===================================================================== */
CREATE TABLE dbo.Roles (
    RoleId      TINYINT       NOT NULL CONSTRAINT PK_Roles PRIMARY KEY,
    RoleCode    VARCHAR(30)   NOT NULL CONSTRAINT UQ_Roles_RoleCode UNIQUE,
    RoleName    NVARCHAR(50)  NOT NULL
);
GO

CREATE TABLE dbo.Users (
    UserId              INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
    Username            NVARCHAR(50)   NOT NULL CONSTRAINT UQ_Users_Username UNIQUE,
    PasswordHash        NVARCHAR(256)  NOT NULL,
    FullName            NVARCHAR(100)  NOT NULL,
    Email               NVARCHAR(254)  NULL,
    RoleId              TINYINT        NOT NULL CONSTRAINT FK_Users_Roles REFERENCES dbo.Roles(RoleId),
    IsActive            BIT            NOT NULL CONSTRAINT DF_Users_IsActive DEFAULT (1),
    MustChangePassword  BIT            NOT NULL CONSTRAINT DF_Users_MustChange DEFAULT (1),
    FailedLoginCount    INT            NOT NULL CONSTRAINT DF_Users_Failed DEFAULT (0),
    LockoutUntil        DATETIME2(0)   NULL,
    LastLoginOn         DATETIME2(0)   NULL,
    CreatedBy           INT            NULL CONSTRAINT FK_Users_CreatedBy REFERENCES dbo.Users(UserId),
    CreatedOn           DATETIME2(0)   NOT NULL CONSTRAINT DF_Users_CreatedOn DEFAULT (SYSUTCDATETIME()),
    ModifiedBy          INT            NULL CONSTRAINT FK_Users_ModifiedBy REFERENCES dbo.Users(UserId),
    ModifiedOn          DATETIME2(0)   NULL
);
GO

/* =====================================================================
   2. Lookups (fixed IDs, seeded by 02_reference_data.sql)
   ===================================================================== */
CREATE TABLE dbo.CallStatuses (
    CallStatusId       TINYINT      NOT NULL CONSTRAINT PK_CallStatuses PRIMARY KEY,
    Name               NVARCHAR(30) NOT NULL CONSTRAINT UQ_CallStatuses_Name UNIQUE,
    CountsAsCalled     BIT          NOT NULL,   -- 0 only for 'Not called'
    CountsAsConnected  BIT          NOT NULL,   -- Connected, Interested
    SortOrder          TINYINT      NOT NULL
);
GO

CREATE TABLE dbo.ScreeningStatuses (
    ScreeningStatusId  TINYINT      NOT NULL CONSTRAINT PK_ScreeningStatuses PRIMARY KEY,
    Name               NVARCHAR(30) NOT NULL CONSTRAINT UQ_ScreeningStatuses_Name UNIQUE,
    SortOrder          TINYINT      NOT NULL
);
GO

CREATE TABLE dbo.PipelineStages (
    StageId           TINYINT      NOT NULL CONSTRAINT PK_PipelineStages PRIMARY KEY,
    Name              NVARCHAR(30) NOT NULL CONSTRAINT UQ_PipelineStages_Name UNIQUE,
    SortOrder         TINYINT      NOT NULL,  -- dropdown order; forward-only rule uses this
    IsInterviewRound  BIT          NOT NULL,  -- Round 1, Round 2, HR Round
    IsTerminal        BIT          NOT NULL   -- Joined, Rejected
);
GO

CREATE TABLE dbo.CandidateSources (
    SourceId   TINYINT      NOT NULL CONSTRAINT PK_CandidateSources PRIMARY KEY,
    Name       NVARCHAR(30) NOT NULL CONSTRAINT UQ_CandidateSources_Name UNIQUE,
    SortOrder  TINYINT      NOT NULL
);
GO

CREATE TABLE dbo.JobPortals (
    PortalId   TINYINT      NOT NULL CONSTRAINT PK_JobPortals PRIMARY KEY,
    Name       NVARCHAR(30) NOT NULL CONSTRAINT UQ_JobPortals_Name UNIQUE,
    SortOrder  TINYINT      NOT NULL
);
GO

/* =====================================================================
   3. Requisitions and job descriptions
   ===================================================================== */
CREATE SEQUENCE dbo.RequisitionCodeSeq AS INT START WITH 101 INCREMENT BY 1;
GO

CREATE TABLE dbo.Requisitions (
    RequisitionId    INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Requisitions PRIMARY KEY,
    ReqCode          VARCHAR(20)    NOT NULL
                     CONSTRAINT DF_Requisitions_ReqCode DEFAULT ('REQ-' + CAST(NEXT VALUE FOR dbo.RequisitionCodeSeq AS VARCHAR(10)))
                     CONSTRAINT UQ_Requisitions_ReqCode UNIQUE,
    Title            NVARCHAR(150)  NOT NULL,
    Location         NVARCHAR(100)  NOT NULL,
    Openings         SMALLINT       NOT NULL CONSTRAINT CK_Requisitions_Openings CHECK (Openings >= 1),
    Status           VARCHAR(10)    NOT NULL CONSTRAINT DF_Requisitions_Status DEFAULT ('Open')
                     CONSTRAINT CK_Requisitions_Status CHECK (Status IN ('Open', 'On hold', 'Closed')),
    RecruiterUserId  INT            NOT NULL CONSTRAINT FK_Requisitions_Recruiter REFERENCES dbo.Users(UserId),
    HireType         VARCHAR(10)    NOT NULL CONSTRAINT DF_Requisitions_HireType DEFAULT ('Internal')
                     CONSTRAINT CK_Requisitions_HireType CHECK (HireType IN ('Internal', 'Client')),
    ClientName       NVARCHAR(150)  NULL,
    IsDeleted        BIT            NOT NULL CONSTRAINT DF_Requisitions_IsDeleted DEFAULT (0),
    CreatedBy        INT            NOT NULL CONSTRAINT FK_Requisitions_CreatedBy REFERENCES dbo.Users(UserId),
    CreatedOn        DATETIME2(0)   NOT NULL CONSTRAINT DF_Requisitions_CreatedOn DEFAULT (SYSUTCDATETIME()),
    ModifiedBy       INT            NULL CONSTRAINT FK_Requisitions_ModifiedBy REFERENCES dbo.Users(UserId),
    ModifiedOn       DATETIME2(0)   NULL,
    -- Start = the day the requisition is created (India date); End = the day it is Closed (cleared if reopened)
    StartDate        DATE           NOT NULL CONSTRAINT DF_Requisitions_StartDate DEFAULT (CAST(SWITCHOFFSET(SYSDATETIMEOFFSET(), '+05:30') AS DATE)),
    EndDate          DATE           NULL,
    -- Client name is kept only for client hires (cleared when Internal)
    CONSTRAINT CK_Requisitions_ClientName CHECK (HireType = 'Client' OR ClientName IS NULL),
    -- End date only (and always) for a closed requisition, never before the start date
    CONSTRAINT CK_Requisitions_EndDate CHECK ((Status = 'Closed' AND EndDate IS NOT NULL AND EndDate >= StartDate)
                                           OR (Status <> 'Closed' AND EndDate IS NULL))
);
GO
CREATE INDEX IX_Requisitions_Recruiter ON dbo.Requisitions (RecruiterUserId, IsDeleted) INCLUDE (Status, Openings);
GO

/* Uploaded files: resumes, PAN copies, JD files. Files live on disk outside the
   web root; this table holds metadata only. 500 KB = 512000 bytes. */
CREATE TABLE dbo.Documents (
    DocumentId        INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Documents PRIMARY KEY,
    OwnerType         VARCHAR(20)    NOT NULL CONSTRAINT CK_Documents_OwnerType CHECK (OwnerType IN ('Candidate', 'Requisition')),
    OwnerId           INT            NOT NULL,
    DocType           VARCHAR(10)    NOT NULL CONSTRAINT CK_Documents_DocType CHECK (DocType IN ('Resume', 'PAN', 'JD')),
    OriginalFileName  NVARCHAR(255)  NOT NULL,
    StoredFileName    NVARCHAR(100)  NOT NULL CONSTRAINT UQ_Documents_StoredFileName UNIQUE,
    ContentType       VARCHAR(100)   NOT NULL,
    SizeBytes         INT            NOT NULL CONSTRAINT CK_Documents_Size CHECK (SizeBytes BETWEEN 1 AND 512000),
    IsDeleted         BIT            NOT NULL CONSTRAINT DF_Documents_IsDeleted DEFAULT (0),
    UploadedBy        INT            NOT NULL CONSTRAINT FK_Documents_UploadedBy REFERENCES dbo.Users(UserId),
    UploadedOn        DATETIME2(0)   NOT NULL CONSTRAINT DF_Documents_UploadedOn DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT CK_Documents_OwnerDocType CHECK (
        (OwnerType = 'Candidate'   AND DocType IN ('Resume', 'PAN')) OR
        (OwnerType = 'Requisition' AND DocType = 'JD'))
);
GO
CREATE INDEX IX_Documents_Owner ON dbo.Documents (OwnerType, OwnerId, DocType) WHERE IsDeleted = 0;
GO

CREATE TABLE dbo.JobDescriptions (
    JobDescriptionId    INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_JobDescriptions PRIMARY KEY,
    RequisitionId       INT            NOT NULL CONSTRAINT FK_JobDescriptions_Requisition REFERENCES dbo.Requisitions(RequisitionId)
                        CONSTRAINT UQ_JobDescriptions_Requisition UNIQUE,
    ExperienceRequired  NVARCHAR(50)   NULL,
    Qualification       NVARCHAR(150)  NULL,
    BudgetRange         NVARCHAR(50)   NULL,
    NoticePeriod        NVARCHAR(50)   NULL,
    KeySkills           NVARCHAR(1000) NULL,
    Responsibilities    NVARCHAR(4000) NULL,
    JdDocumentId        INT            NULL CONSTRAINT FK_JobDescriptions_Document REFERENCES dbo.Documents(DocumentId),
    CreatedBy           INT            NOT NULL CONSTRAINT FK_JobDescriptions_CreatedBy REFERENCES dbo.Users(UserId),
    CreatedOn           DATETIME2(0)   NOT NULL CONSTRAINT DF_JobDescriptions_CreatedOn DEFAULT (SYSUTCDATETIME()),
    ModifiedBy          INT            NULL CONSTRAINT FK_JobDescriptions_ModifiedBy REFERENCES dbo.Users(UserId),
    ModifiedOn          DATETIME2(0)   NULL,
    -- Business rule: key skills OR responsibilities is required
    CONSTRAINT CK_JobDescriptions_Content CHECK (
        LEN(LTRIM(RTRIM(ISNULL(KeySkills, N'')))) > 0 OR
        LEN(LTRIM(RTRIM(ISNULL(Responsibilities, N'')))) > 0)
);
GO

CREATE TABLE dbo.RequisitionPostings (
    RequisitionId  INT          NOT NULL CONSTRAINT FK_RequisitionPostings_Requisition REFERENCES dbo.Requisitions(RequisitionId),
    PortalId       TINYINT      NOT NULL CONSTRAINT FK_RequisitionPostings_Portal REFERENCES dbo.JobPortals(PortalId),
    IsPosted       BIT          NOT NULL CONSTRAINT DF_RequisitionPostings_IsPosted DEFAULT (0),
    PostedOn       DATE         NULL,
    ModifiedBy     INT          NULL CONSTRAINT FK_RequisitionPostings_ModifiedBy REFERENCES dbo.Users(UserId),
    ModifiedOn     DATETIME2(0) NULL,
    CONSTRAINT PK_RequisitionPostings PRIMARY KEY (RequisitionId, PortalId)
);
GO

/* =====================================================================
   4. Candidates and applications (one candidate -> many requisitions)
   ===================================================================== */
CREATE TABLE dbo.Candidates (
    CandidateId    INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Candidates PRIMARY KEY,
    FullName       NVARCHAR(100)  NOT NULL,
    Mobile         CHAR(10)       NOT NULL CONSTRAINT UQ_Candidates_Mobile UNIQUE
                   CONSTRAINT CK_Candidates_Mobile CHECK (Mobile LIKE '[6-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9]'),
    Email          NVARCHAR(254)  NOT NULL CONSTRAINT UQ_Candidates_Email UNIQUE
                   CONSTRAINT CK_Candidates_Email CHECK (Email LIKE '%_@_%._%'),
    ExperienceYrs  DECIMAL(4,1)   NOT NULL CONSTRAINT CK_Candidates_Experience CHECK (ExperienceYrs BETWEEN 0 AND 60),
    Location       NVARCHAR(100)  NULL,
    Qualification  NVARCHAR(100)  NULL,
    CtcLpa         DECIMAL(6,2)   NULL CONSTRAINT CK_Candidates_Ctc CHECK (CtcLpa > 0),
    SourceId       TINYINT        NOT NULL CONSTRAINT FK_Candidates_Source REFERENCES dbo.CandidateSources(SourceId),
    CreatedBy      INT            NOT NULL CONSTRAINT FK_Candidates_CreatedBy REFERENCES dbo.Users(UserId),
    CreatedOn      DATETIME2(0)   NOT NULL CONSTRAINT DF_Candidates_CreatedOn DEFAULT (SYSUTCDATETIME()),
    ModifiedBy     INT            NULL CONSTRAINT FK_Candidates_ModifiedBy REFERENCES dbo.Users(UserId),
    ModifiedOn     DATETIME2(0)   NULL,
    -- Business rule: CTC is mandatory when experience > 0
    CONSTRAINT CK_Candidates_CtcRequired CHECK (ExperienceYrs = 0 OR CtcLpa IS NOT NULL)
);
GO

/* Screening IDs: 1 Pending, 2 Shortlisted, 3 Rejected.
   Stage IDs   : 1 Shortlisted ... 9 Joined, 10 Rejected (see 02_reference_data.sql).
   StageId is NULL until the candidate is shortlisted. */
CREATE TABLE dbo.CandidateApplications (
    ApplicationId      INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CandidateApplications PRIMARY KEY,
    CandidateId        INT          NOT NULL CONSTRAINT FK_Applications_Candidate REFERENCES dbo.Candidates(CandidateId),
    RequisitionId      INT          NOT NULL CONSTRAINT FK_Applications_Requisition REFERENCES dbo.Requisitions(RequisitionId),
    CallStatusId       TINYINT      NOT NULL CONSTRAINT DF_Applications_Call DEFAULT (1)
                       CONSTRAINT FK_Applications_CallStatus REFERENCES dbo.CallStatuses(CallStatusId),
    CallDate           DATE         NULL,   -- date of the latest call-status change (no time, per 3 Dec decision)
    ScreeningStatusId  TINYINT      NOT NULL CONSTRAINT DF_Applications_Screening DEFAULT (1)
                       CONSTRAINT FK_Applications_Screening REFERENCES dbo.ScreeningStatuses(ScreeningStatusId),
    StageId            TINYINT      NULL CONSTRAINT FK_Applications_Stage REFERENCES dbo.PipelineStages(StageId),
    IsActive           BIT          NOT NULL CONSTRAINT DF_Applications_IsActive DEFAULT (1),
    CreatedBy          INT          NOT NULL CONSTRAINT FK_Applications_CreatedBy REFERENCES dbo.Users(UserId),
    CreatedOn          DATETIME2(0) NOT NULL CONSTRAINT DF_Applications_CreatedOn DEFAULT (SYSUTCDATETIME()),
    ModifiedBy         INT          NULL CONSTRAINT FK_Applications_ModifiedBy REFERENCES dbo.Users(UserId),
    ModifiedOn         DATETIME2(0) NULL,
    CONSTRAINT UQ_Applications_CandidateRequisition UNIQUE (CandidateId, RequisitionId),
    CONSTRAINT CK_Applications_CallDate CHECK (CallStatusId = 1 OR CallDate IS NOT NULL),
    CONSTRAINT CK_Applications_StageByScreening CHECK (
        (ScreeningStatusId = 1 AND StageId IS NULL) OR
        (ScreeningStatusId = 2 AND StageId IS NOT NULL) OR
        (ScreeningStatusId = 3 AND StageId = 10))
);
GO
CREATE INDEX IX_Applications_Requisition ON dbo.CandidateApplications (RequisitionId)
    INCLUDE (CallStatusId, CallDate, ScreeningStatusId, StageId) WHERE IsActive = 1;
GO

CREATE TABLE dbo.Interviews (
    InterviewId    INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Interviews PRIMARY KEY,
    ApplicationId  INT            NOT NULL CONSTRAINT FK_Interviews_Application REFERENCES dbo.CandidateApplications(ApplicationId),
    StageId        TINYINT        NOT NULL CONSTRAINT FK_Interviews_Stage REFERENCES dbo.PipelineStages(StageId)
                   CONSTRAINT CK_Interviews_Round CHECK (StageId IN (4, 5, 6)),  -- Round 1, Round 2, HR Round
    ScheduledAt    DATETIME2(0)   NOT NULL,
    Feedback       NVARCHAR(2000) NULL,
    CreatedBy      INT            NOT NULL CONSTRAINT FK_Interviews_CreatedBy REFERENCES dbo.Users(UserId),
    CreatedOn      DATETIME2(0)   NOT NULL CONSTRAINT DF_Interviews_CreatedOn DEFAULT (SYSUTCDATETIME()),
    ModifiedBy     INT            NULL CONSTRAINT FK_Interviews_ModifiedBy REFERENCES dbo.Users(UserId),
    ModifiedOn     DATETIME2(0)   NULL,
    CONSTRAINT UQ_Interviews_ApplicationRound UNIQUE (ApplicationId, StageId)
);
GO

/* Running remarks log (never overwritten) */
CREATE TABLE dbo.ApplicationRemarks (
    RemarkId       INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ApplicationRemarks PRIMARY KEY,
    ApplicationId  INT            NOT NULL CONSTRAINT FK_Remarks_Application REFERENCES dbo.CandidateApplications(ApplicationId),
    RemarkText     NVARCHAR(1000) NOT NULL CONSTRAINT CK_Remarks_Text CHECK (LEN(LTRIM(RTRIM(RemarkText))) > 0),
    CreatedBy      INT            NOT NULL CONSTRAINT FK_Remarks_CreatedBy REFERENCES dbo.Users(UserId),
    CreatedOn      DATETIME2(0)   NOT NULL CONSTRAINT DF_Remarks_CreatedOn DEFAULT (SYSUTCDATETIME())
);
GO
CREATE INDEX IX_Remarks_Application ON dbo.ApplicationRemarks (ApplicationId, CreatedOn);
GO

/* Audit trail of every call / screening / stage change.
   Also the source for "calls today" and daily KPIs (ActionDate). */
CREATE TABLE dbo.StatusHistory (
    HistoryId      BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_StatusHistory PRIMARY KEY,
    ApplicationId  INT           NOT NULL CONSTRAINT FK_StatusHistory_Application REFERENCES dbo.CandidateApplications(ApplicationId),
    FieldName      VARCHAR(10)   NOT NULL CONSTRAINT CK_StatusHistory_Field CHECK (FieldName IN ('Call', 'Screening', 'Stage')),
    OldValue       NVARCHAR(30)  NULL,
    NewValue       NVARCHAR(30)  NOT NULL,
    ActionDate     DATE          NOT NULL CONSTRAINT DF_StatusHistory_ActionDate DEFAULT (CAST(GETDATE() AS DATE)),
    ChangedBy      INT           NOT NULL CONSTRAINT FK_StatusHistory_ChangedBy REFERENCES dbo.Users(UserId),
    ChangedOn      DATETIME2(0)  NOT NULL CONSTRAINT DF_StatusHistory_ChangedOn DEFAULT (SYSUTCDATETIME())
);
GO
CREATE INDEX IX_StatusHistory_Application ON dbo.StatusHistory (ApplicationId, ChangedOn);
CREATE INDEX IX_StatusHistory_Daily ON dbo.StatusHistory (ActionDate, FieldName) INCLUDE (ApplicationId, NewValue, ChangedBy);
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

/* Daily KPI targets per recruiter (HR Manager edits) */
CREATE TABLE dbo.KpiTargets (
    KpiTargetId      INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_KpiTargets PRIMARY KEY,
    RecruiterUserId  INT           NOT NULL CONSTRAINT FK_KpiTargets_Recruiter REFERENCES dbo.Users(UserId),
    KpiCode          VARCHAR(20)   NOT NULL CONSTRAINT CK_KpiTargets_Code CHECK (KpiCode IN
                     ('CALLS', 'CONNECT_RATE', 'SHORTLISTED', 'SCHEDULED', 'SELECTED', 'ONBOARDED')),
    TargetValue      DECIMAL(7,2)  NOT NULL CONSTRAINT CK_KpiTargets_Value CHECK (TargetValue >= 0),
    ModifiedBy       INT           NULL CONSTRAINT FK_KpiTargets_ModifiedBy REFERENCES dbo.Users(UserId),
    ModifiedOn       DATETIME2(0)  NULL,
    CONSTRAINT UQ_KpiTargets_RecruiterKpi UNIQUE (RecruiterUserId, KpiCode)
);
GO

/* General audit of edits to requisitions, JDs, candidates and users (recommendation) */
CREATE TABLE dbo.AuditLog (
    AuditId     BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_AuditLog PRIMARY KEY,
    EntityName  VARCHAR(50)    NOT NULL,
    EntityId    INT            NOT NULL,
    Action      VARCHAR(10)    NOT NULL CONSTRAINT CK_AuditLog_Action CHECK (Action IN ('Create', 'Update', 'Delete')),
    Summary     NVARCHAR(1000) NULL,
    ChangedBy   INT            NOT NULL CONSTRAINT FK_AuditLog_ChangedBy REFERENCES dbo.Users(UserId),
    ChangedOn   DATETIME2(0)   NOT NULL CONSTRAINT DF_AuditLog_ChangedOn DEFAULT (SYSUTCDATETIME())
);
GO
CREATE INDEX IX_AuditLog_Entity ON dbo.AuditLog (EntityName, EntityId, ChangedOn);
GO

PRINT 'ATS schema created: 19 tables + 1 sequence.';
GO

SET NOEXEC OFF;  -- re-enable execution for this session
GO
