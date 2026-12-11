/* =====================================================================
   ATS Phase 1 (new design) - schema additions for ATS_Phase1_NK
   Run after 01 and 02 in the NEW database only. Safe to run more than once.
   Adds:
     Candidates            + CurrentCompany, ExpectedCtcLpa, NoticePeriod
     CandidateApplications + CallbackAt (call console), KekaPushedOn / KekaPushedBy (manual KEKA hand-over)
     Interviews            + round type, duration, mode, meeting details, notes, status, outcome, cancellation
                           one ACTIVE interview per round (cancelled / no-show rows stay as history)
     Interviewers, InterviewPanelMembers, InterviewScorecards, ScorecardRatings, InterviewEvents, EvaluationCriteria
   ===================================================================== */
SET NOCOUNT ON;
GO
IF DB_NAME() <> N'ATS_Phase1_NK'
BEGIN
    RAISERROR('Run this script in the ATS_Phase1_NK database. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END;
GO

/* ---------- Candidates ---------- */
IF COL_LENGTH('dbo.Candidates', 'CurrentCompany') IS NULL
    ALTER TABLE dbo.Candidates ADD
        CurrentCompany  NVARCHAR(150) NULL,
        ExpectedCtcLpa  DECIMAL(6,2)  NULL CONSTRAINT CK_Candidates_ExpectedCtc CHECK (ExpectedCtcLpa > 0),
        NoticePeriod    NVARCHAR(30)  NULL;
GO

/* ---------- Applications ---------- */
IF COL_LENGTH('dbo.CandidateApplications', 'CallbackAt') IS NULL
    ALTER TABLE dbo.CandidateApplications ADD
        CallbackAt    DATETIME2(0) NULL,
        KekaPushedOn  DATETIME2(0) NULL,
        KekaPushedBy  INT          NULL CONSTRAINT FK_Applications_KekaPushedBy REFERENCES dbo.Users(UserId);
GO

/* ---------- Interviews ---------- */
IF COL_LENGTH('dbo.Interviews', 'RoundType') IS NULL
    ALTER TABLE dbo.Interviews ADD
        RoundType        VARCHAR(12)    NOT NULL CONSTRAINT DF_Interviews_RoundType DEFAULT ('Technical')
                         CONSTRAINT CK_Interviews_RoundType CHECK (RoundType IN ('Technical', 'Managerial', 'HR', 'Client')),
        DurationMin      SMALLINT       NOT NULL CONSTRAINT DF_Interviews_Duration DEFAULT (45)
                         CONSTRAINT CK_Interviews_Duration CHECK (DurationMin BETWEEN 15 AND 240),
        Mode             VARCHAR(10)    NOT NULL CONSTRAINT DF_Interviews_Mode DEFAULT ('Online')
                         CONSTRAINT CK_Interviews_Mode CHECK (Mode IN ('Online', 'Offline', 'Telephonic')),
        Platform         NVARCHAR(40)   NULL,
        MeetingLink      NVARCHAR(500)  NULL,
        Location         NVARCHAR(200)  NULL,
        ContactPhone     CHAR(10)       NULL,
        CandidateNote    NVARCHAR(1000) NULL,
        PanelNote        NVARCHAR(1000) NULL,
        Status           VARCHAR(10)    NOT NULL CONSTRAINT DF_Interviews_Status DEFAULT ('Scheduled')
                         CONSTRAINT CK_Interviews_Status CHECK (Status IN ('Scheduled', 'Completed', 'Cancelled', 'NoShow')),
        RescheduleCount  TINYINT        NOT NULL CONSTRAINT DF_Interviews_Resched DEFAULT (0),
        Outcome          VARCHAR(15)    NULL
                         CONSTRAINT CK_Interviews_Outcome CHECK (Outcome IN ('Selected', 'Further round', 'On hold', 'Rejected')),
        CancelReason     NVARCHAR(200)  NULL,
        CancelledOn      DATETIME2(0)   NULL,
        CancelledBy      INT            NULL CONSTRAINT FK_Interviews_CancelledBy REFERENCES dbo.Users(UserId);
GO
/* One active interview per application and round; cancelled / no-show rows are kept as history.
   (Changes the constraint in the NEW database only.) */
IF EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = 'UQ_Interviews_ApplicationRound')
    ALTER TABLE dbo.Interviews DROP CONSTRAINT UQ_Interviews_ApplicationRound;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_Interviews_ActiveRound')
    CREATE UNIQUE INDEX UX_Interviews_ActiveRound ON dbo.Interviews (ApplicationId, StageId) WHERE Status IN ('Scheduled', 'Completed');
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Interviews_ScheduledAt')
    CREATE INDEX IX_Interviews_ScheduledAt ON dbo.Interviews (ScheduledAt) INCLUDE (ApplicationId, StageId, Status);
GO

/* ---------- Interview panel ---------- */
IF OBJECT_ID('dbo.Interviewers') IS NULL
CREATE TABLE dbo.Interviewers (
    InterviewerId  INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Interviewers PRIMARY KEY,
    FullName       NVARCHAR(100) NOT NULL,
    Title          NVARCHAR(100) NULL,
    Department     NVARCHAR(100) NULL,
    Email          NVARCHAR(254) NULL CONSTRAINT UQ_Interviewers_Email UNIQUE,
    UserId         INT           NULL CONSTRAINT FK_Interviewers_User REFERENCES dbo.Users(UserId),  -- set when the person also signs in to the ATS
    IsActive       BIT           NOT NULL CONSTRAINT DF_Interviewers_IsActive DEFAULT (1),
    CreatedOn      DATETIME2(0)  NOT NULL CONSTRAINT DF_Interviewers_CreatedOn DEFAULT (SYSUTCDATETIME())
);
GO
IF OBJECT_ID('dbo.InterviewPanelMembers') IS NULL
CREATE TABLE dbo.InterviewPanelMembers (
    InterviewId    INT NOT NULL CONSTRAINT FK_Panel_Interview REFERENCES dbo.Interviews(InterviewId),
    InterviewerId  INT NOT NULL CONSTRAINT FK_Panel_Interviewer REFERENCES dbo.Interviewers(InterviewerId),
    IsLead         BIT NOT NULL CONSTRAINT DF_Panel_IsLead DEFAULT (0),
    CONSTRAINT PK_InterviewPanelMembers PRIMARY KEY (InterviewId, InterviewerId)
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Panel_Interviewer')
    CREATE INDEX IX_Panel_Interviewer ON dbo.InterviewPanelMembers (InterviewerId);
GO

/* ---------- Evaluation criteria per round type ---------- */
IF OBJECT_ID('dbo.EvaluationCriteria') IS NULL
CREATE TABLE dbo.EvaluationCriteria (
    CriterionId    SMALLINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_EvaluationCriteria PRIMARY KEY,
    RoundType      VARCHAR(12)   NOT NULL CONSTRAINT CK_Criteria_RoundType CHECK (RoundType IN ('Technical', 'Managerial', 'HR', 'Client')),
    Name           NVARCHAR(100) NOT NULL,
    Hint           NVARCHAR(200) NULL,
    IsRoleSpecific BIT           NOT NULL CONSTRAINT DF_Criteria_RoleSpecific DEFAULT (0),  -- 1 = listed under "Role-specific competencies"
    SortOrder      TINYINT       NOT NULL,
    CONSTRAINT UQ_Criteria_RoundName UNIQUE (RoundType, Name)
);
GO

/* ---------- Scorecards (one per panel member per interview) ---------- */
IF OBJECT_ID('dbo.InterviewScorecards') IS NULL
CREATE TABLE dbo.InterviewScorecards (
    ScorecardId     INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_InterviewScorecards PRIMARY KEY,
    InterviewId     INT            NOT NULL CONSTRAINT FK_Scorecards_Interview REFERENCES dbo.Interviews(InterviewId),
    InterviewerId   INT            NOT NULL CONSTRAINT FK_Scorecards_Interviewer REFERENCES dbo.Interviewers(InterviewerId),
    OverallRating   TINYINT        NOT NULL CONSTRAINT CK_Scorecards_Overall CHECK (OverallRating BETWEEN 1 AND 5),
    Recommendation  VARCHAR(15)    NOT NULL CONSTRAINT CK_Scorecards_Rec CHECK (Recommendation IN ('Selected', 'Further round', 'On hold', 'Rejected')),
    Strengths       NVARCHAR(1000) NOT NULL,
    Improvements    NVARCHAR(1000) NULL,
    Comments        NVARCHAR(2000) NOT NULL,
    RecordedBy      INT            NOT NULL CONSTRAINT FK_Scorecards_RecordedBy REFERENCES dbo.Users(UserId),  -- Phase 1: the recruiter records it
    RecordedOn      DATETIME2(0)   NOT NULL CONSTRAINT DF_Scorecards_RecordedOn DEFAULT (SYSUTCDATETIME()),
    ModifiedOn      DATETIME2(0)   NULL,
    CONSTRAINT UQ_Scorecards_InterviewMember UNIQUE (InterviewId, InterviewerId)
);
GO
IF OBJECT_ID('dbo.ScorecardRatings') IS NULL
CREATE TABLE dbo.ScorecardRatings (
    ScorecardId  INT           NOT NULL CONSTRAINT FK_Ratings_Scorecard REFERENCES dbo.InterviewScorecards(ScorecardId),
    Criterion    NVARCHAR(100) NOT NULL,
    IsRoleSpecific BIT         NOT NULL CONSTRAINT DF_Ratings_RoleSpecific DEFAULT (0),
    Rating       TINYINT       NOT NULL CONSTRAINT CK_Ratings_Rating CHECK (Rating BETWEEN 1 AND 5),
    CONSTRAINT PK_ScorecardRatings PRIMARY KEY (ScorecardId, Criterion)
);
GO

/* ---------- Interview history (scheduled, rescheduled, edited, cancelled, no-show, feedback) ---------- */
IF OBJECT_ID('dbo.InterviewEvents') IS NULL
CREATE TABLE dbo.InterviewEvents (
    EventId        BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_InterviewEvents PRIMARY KEY,
    InterviewId    INT           NOT NULL CONSTRAINT FK_Events_Interview REFERENCES dbo.Interviews(InterviewId),
    EventType      VARCHAR(12)   NOT NULL CONSTRAINT CK_Events_Type CHECK (EventType IN ('Scheduled', 'Rescheduled', 'Edited', 'Cancelled', 'NoShow', 'Feedback')),
    Details        NVARCHAR(500) NOT NULL,
    CreatedBy      INT           NOT NULL CONSTRAINT FK_Events_CreatedBy REFERENCES dbo.Users(UserId),
    CreatedOn      DATETIME2(0)  NOT NULL CONSTRAINT DF_Events_CreatedOn DEFAULT (SYSUTCDATETIME())
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Events_Interview')
    CREATE INDEX IX_Events_Interview ON dbo.InterviewEvents (InterviewId, CreatedOn);
GO

/* ---------- Reference data: evaluation criteria ---------- */
MERGE dbo.EvaluationCriteria AS t
USING (VALUES
    ('Technical',  N'Technical skills',              N'Depth in the core skills listed in the JD', 0, 1),
    ('Technical',  N'Problem solving',               N'Approach to new or tricky scenarios', 0, 2),
    ('Technical',  N'Communication',                 N'Clarity, structure and listening', 0, 3),
    ('Managerial', N'Domain & delivery knowledge',   N'Delivery experience on similar projects', 0, 1),
    ('Managerial', N'Problem solving & ownership',   N'Takes ownership of outcomes', 0, 2),
    ('Managerial', N'Communication & stakeholders',  N'Handles clients and teams well', 0, 3),
    ('Managerial', N'Ownership',                     NULL, 1, 4),
    ('Managerial', N'Stakeholder management',        NULL, 1, 5),
    ('Managerial', N'Planning & estimation',         NULL, 1, 6),
    ('HR',         N'Role understanding',            N'Knows the role, company and expectations', 0, 1),
    ('HR',         N'Attitude & culture fit',        N'Values, motivation and team fit', 0, 2),
    ('HR',         N'Communication',                 N'Clarity and professionalism', 0, 3),
    ('HR',         N'Compensation alignment',        NULL, 1, 4),
    ('HR',         N'Joining readiness',             NULL, 1, 5),
    ('HR',         N'Long-term intent',              NULL, 1, 6),
    ('Client',     N'Technical depth (client view)', N'As judged by the client panel', 0, 1),
    ('Client',     N'Client scenarios',              N'Solves the client''s real situations', 0, 2),
    ('Client',     N'Client communication',          N'Confidence in client conversations', 0, 3)
) AS s (RoundType, Name, Hint, IsRoleSpecific, SortOrder)
ON t.RoundType = s.RoundType AND t.Name = s.Name
WHEN NOT MATCHED THEN INSERT (RoundType, Name, Hint, IsRoleSpecific, SortOrder) VALUES (s.RoundType, s.Name, s.Hint, s.IsRoleSpecific, s.SortOrder);
GO
/* Technical and Client rounds: role-specific competencies are the requisition's JD key skills (no rows here). */
PRINT '08_phase1_schema.sql completed.';
GO
