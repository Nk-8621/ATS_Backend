/* =====================================================================
   ATS Phase 1 - Sample data (development and test environments ONLY)
   Based on the CarbyneTech V2 prototype data.
   Run after 01_create_schema.sql and 02_reference_data.sql.

   Users (password hashes are placeholders - see note below):
     1 hrmanager  HR Manager
     2 anil       Recruiter  (REQ-101, REQ-104)
     3 priya      Recruiter  (REQ-102, REQ-105)
     4 kiran      Recruiter  (REQ-103)

   NOTE: PasswordHash holds a placeholder. Set real passwords through the
   application (or its dev seeder) using the same hashing the API uses.
   MustChangePassword = 1 forces a change at first login.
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
BEGIN TRANSACTION;

DECLARE @Today DATE = CAST(GETDATE() AS DATE);

/* ---------------- Users ---------------- */
SET IDENTITY_INSERT dbo.Users ON;
INSERT INTO dbo.Users (UserId, Username, PasswordHash, FullName, Email, RoleId, IsActive, MustChangePassword) VALUES
    (1, N'hrmanager', N'SEED-PLACEHOLDER-SET-VIA-APP', N'HR Manager', N'hr.manager@example.com', 2, 1, 1),
    (2, N'anil',      N'SEED-PLACEHOLDER-SET-VIA-APP', N'Anil',       N'anil@example.com',       1, 1, 1),
    (3, N'priya',     N'SEED-PLACEHOLDER-SET-VIA-APP', N'Priya',      N'priya@example.com',      1, 1, 1),
    (4, N'kiran',     N'SEED-PLACEHOLDER-SET-VIA-APP', N'Kiran',      N'kiran@example.com',      1, 1, 1);
SET IDENTITY_INSERT dbo.Users OFF;

/* ---------------- Requisitions ---------------- */
SET IDENTITY_INSERT dbo.Requisitions ON;
-- StartDate is spread over the last few weeks so durations look realistic.
INSERT INTO dbo.Requisitions (RequisitionId, ReqCode, Title, Location, Openings, Status, RecruiterUserId, HireType, ClientName, CreatedBy, StartDate) VALUES
    (1, 'REQ-101', N'SAP HCM Consultant',  N'Hyderabad', 2, 'Open', 2, 'Client',   N'Acme Retail',   1, DATEADD(DAY, -30, CAST(GETDATE() AS DATE))),
    (2, 'REQ-102', N'Power BI Developer',  N'Hyderabad', 1, 'Open', 3, 'Internal', NULL,             1, DATEADD(DAY, -21, CAST(GETDATE() AS DATE))),
    (3, 'REQ-103', N'Business Analyst',    N'Bengaluru', 3, 'Open', 4, 'Client',   N'Globex Pharma', 1, DATEADD(DAY, -14, CAST(GETDATE() AS DATE))),
    (4, 'REQ-104', N'SAP Fiori Developer', N'Hyderabad', 2, 'Open', 2, 'Client',   N'Acme Retail',   1, DATEADD(DAY, -10, CAST(GETDATE() AS DATE))),
    (5, 'REQ-105', N'HR Executive',        N'Hyderabad', 1, 'Open', 3, 'Internal', NULL,             1, DATEADD(DAY, -3,  CAST(GETDATE() AS DATE)));
SET IDENTITY_INSERT dbo.Requisitions OFF;

-- Codes REQ-101..105 were inserted explicitly; continue the sequence after them.
ALTER SEQUENCE dbo.RequisitionCodeSeq RESTART WITH 106;

/* ---------------- Portal postings ---------------- */
INSERT INTO dbo.RequisitionPostings (RequisitionId, PortalId, IsPosted, PostedOn) VALUES
    (1, 1, 1, DATEADD(DAY, -10, @Today)), (1, 2, 1, DATEADD(DAY, -10, @Today)), (1, 3, 0, NULL),
    (2, 1, 1, DATEADD(DAY, -8,  @Today)), (2, 2, 0, NULL),                      (2, 3, 0, NULL),
    (3, 1, 1, DATEADD(DAY, -12, @Today)), (3, 2, 1, DATEADD(DAY, -12, @Today)), (3, 3, 1, DATEADD(DAY, -11, @Today)),
    (4, 1, 1, DATEADD(DAY, -6,  @Today)), (4, 2, 0, NULL),                      (4, 3, 0, NULL),
    (5, 1, 0, NULL),                      (5, 2, 1, DATEADD(DAY, -5,  @Today)), (5, 3, 0, NULL);

/* ---------------- JD files (metadata only; put matching files in the upload folder) ---------------- */
SET IDENTITY_INSERT dbo.Documents ON;
INSERT INTO dbo.Documents (DocumentId, OwnerType, OwnerId, DocType, OriginalFileName, StoredFileName, ContentType, SizeBytes, UploadedBy) VALUES
    (1, 'Requisition', 1, 'JD', N'JD_REQ-101_SAP_HCM.pdf', N'jd-req101-sample.pdf', 'application/pdf', 245760, 2),
    (2, 'Requisition', 3, 'JD', N'JD_REQ-103_BA.pdf',      N'jd-req103-sample.pdf', 'application/pdf', 198656, 4);
SET IDENTITY_INSERT dbo.Documents OFF;

/* ---------------- Job descriptions (REQ-104 and REQ-105 intentionally missing) ---------------- */
INSERT INTO dbo.JobDescriptions (RequisitionId, ExperienceRequired, Qualification, BudgetRange, NoticePeriod, KeySkills, Responsibilities, JdDocumentId, CreatedBy) VALUES
    (1, N'5-8 yrs', N'B.Tech / MCA',  N'14-20 LPA', N'Up to 30 days',
        N'SAP HCM, Payroll, Fiori, SuccessFactors',
        N'Configure and support SAP HCM modules; run payroll cycles; coordinate with client stakeholders on change requests.', 1, 2),
    (2, N'3-5 yrs', N'Any graduate',  N'8-12 LPA',  N'Up to 30 days',
        N'Power BI, DAX, SQL, data modelling',
        N'Build and maintain HR and finance dashboards; automate refreshes; gather reporting requirements.', NULL, 3),
    (3, N'4-7 yrs', N'MBA / B.Tech',  N'12-18 LPA', N'Up to 45 days',
        N'Requirement gathering, SAP functional, UAT',
        N'Document business requirements, prepare functional specs, run UAT and support go-live.', 2, 4);

/* ---------------- Candidates and applications ----------------
   CallOffset = days before today of the latest call (NULL = not called).
   Screening: 1 Pending, 2 Shortlisted, 3 Rejected. Stage NULL until shortlisted. */
DECLARE @Seed TABLE (
    Id INT, FullName NVARCHAR(100), ReqId INT, CallStatusId TINYINT, ScreeningStatusId TINYINT, StageId TINYINT,
    Exp DECIMAL(4,1), Location NVARCHAR(100), Qual NVARCHAR(100), Ctc DECIMAL(6,2), SourceId TINYINT, CallOffset INT);

INSERT INTO @Seed VALUES
    ( 1, N'Ravi Kumar',   1, 2, 2, 9,    5, N'Hyderabad',    N'B.Tech', 12, 2, 20),
    ( 2, N'Sneha Rao',    1, 2, 2, 8,    6, N'Pune',         N'MCA',    14, 3, 15),
    ( 3, N'Imran Shaikh', 1, 2, 2, 5,    4, N'Hyderabad',    N'MBA',    11, 2, 9),
    ( 4, N'Kavya Menon',  1, 4, 1, NULL, 7, N'Chennai',      N'B.Sc',   16, 4, 0),
    ( 5, N'Arun Das',     1, 1, 1, NULL, 5, N'Hyderabad',    N'M.Tech', 13, 2, NULL),
    ( 6, N'Divya Nair',   2, 5, 2, 7,    4, N'Bengaluru',    N'B.Tech', 10, 3, 14),
    ( 7, N'Karthik S',    2, 2, 2, 3,    3, N'Hyderabad',    N'MCA',     9, 2, 2),
    ( 8, N'Pooja Sharma', 2, 2, 3, 10,   2, N'Mumbai',       N'MBA',     8, 1, 6),
    ( 9, N'Vikram Singh', 2, 3, 1, NULL, 4, N'Hyderabad',    N'B.Sc',    9, 2, 0),
    (10, N'Meera Joshi',  2, 2, 2, 2,    3, N'Pune',         N'M.Tech',  8, 3, 1),
    (11, N'Suresh Babu',  3, 2, 2, 8,    6, N'Bengaluru',    N'B.Tech', 15, 2, 16),
    (12, N'Neha Gupta',   3, 2, 2, 6,    5, N'Bengaluru',    N'MCA',    13, 3, 8),
    (13, N'Rahul Verma',  3, 5, 2, 1,    7, N'Hyderabad',    N'MBA',    17, 4, 0),
    (14, N'Lakshmi P',    3, 6, 3, 10,   4, N'Chennai',      N'B.Sc',   12, 2, 4),
    (15, N'Mohan Raj',    3, 4, 1, NULL, 6, N'Bengaluru',    N'M.Tech', 14, 2, 0),
    (16, N'Farah Khan',   4, 2, 2, 9,    4, N'Hyderabad',    N'B.Tech', 10, 3, 18),
    (17, N'Sandeep K',    4, 2, 2, 7,    5, N'Hyderabad',    N'MCA',    12, 2, 11),
    (18, N'Priyanka M',   4, 2, 2, 4,    3, N'Pune',         N'MBA',     9, 5, 3),
    (19, N'Naveen Kumar', 4, 3, 1, NULL, 4, N'Hyderabad',    N'B.Sc',   10, 2, 0),
    (20, N'Swathi R',     4, 1, 1, NULL, 3, N'Vijayawada',   N'M.Tech',  8, 2, NULL),
    (21, N'Harish B',     5, 2, 2, 4,    3, N'Hyderabad',    N'B.Tech',  6, 4, 4),
    (22, N'Deepa Joshi',  5, 5, 2, 2,    4, N'Hyderabad',    N'MCA',     7, 3, 0),
    (23, N'Ajay Menon',   5, 2, 3, 10,   2, N'Hyderabad',    N'MBA',     5, 5, 5),
    (24, N'Ritu Agarwal', 5, 4, 1, NULL, 3, N'Secunderabad', N'B.Sc',    6, 2, 0),
    (25, N'Tarun Nair',   5, 1, 1, NULL, 2, N'Hyderabad',    N'M.Tech',  5, 1, NULL);

SET IDENTITY_INSERT dbo.Candidates ON;
INSERT INTO dbo.Candidates (CandidateId, FullName, Mobile, Email, ExperienceYrs, Location, Qualification, CtcLpa, SourceId, CreatedBy)
SELECT s.Id,
       s.FullName,
       CAST(9848010000 + s.Id AS CHAR(10)),
       LOWER(LEFT(s.FullName, CHARINDEX(N' ', s.FullName + N' ') - 1)) + N'@mail.com',
       s.Exp, s.Location, s.Qual, s.Ctc, s.SourceId,
       r.RecruiterUserId
FROM @Seed s
JOIN dbo.Requisitions r ON r.RequisitionId = s.ReqId;
SET IDENTITY_INSERT dbo.Candidates OFF;

SET IDENTITY_INSERT dbo.CandidateApplications ON;
INSERT INTO dbo.CandidateApplications (ApplicationId, CandidateId, RequisitionId, CallStatusId, CallDate, ScreeningStatusId, StageId, CreatedBy)
SELECT s.Id, s.Id, s.ReqId, s.CallStatusId,
       CASE WHEN s.CallOffset IS NULL THEN NULL ELSE DATEADD(DAY, -s.CallOffset, @Today) END,
       s.ScreeningStatusId, s.StageId, r.RecruiterUserId
FROM @Seed s
JOIN dbo.Requisitions r ON r.RequisitionId = s.ReqId;

-- One candidate linked to a second requisition (one candidate -> many requisitions)
INSERT INTO dbo.CandidateApplications (ApplicationId, CandidateId, RequisitionId, CallStatusId, CallDate, ScreeningStatusId, StageId, CreatedBy)
VALUES (26, 18, 1, 2, @Today, 1, NULL, 2);   -- Priyanka M: REQ-104 and REQ-101
SET IDENTITY_INSERT dbo.CandidateApplications OFF;

/* ---------------- Status history (audit trail + daily KPI source) ---------------- */
-- Call changes
INSERT INTO dbo.StatusHistory (ApplicationId, FieldName, OldValue, NewValue, ActionDate, ChangedBy)
SELECT a.ApplicationId, 'Call', N'Not called', cs.Name, a.CallDate, r.RecruiterUserId
FROM dbo.CandidateApplications a
JOIN dbo.CallStatuses cs ON cs.CallStatusId = a.CallStatusId
JOIN dbo.Requisitions r  ON r.RequisitionId = a.RequisitionId
WHERE a.CallStatusId <> 1;

-- Screening decisions
INSERT INTO dbo.StatusHistory (ApplicationId, FieldName, OldValue, NewValue, ActionDate, ChangedBy)
SELECT a.ApplicationId, 'Screening', N'Pending', ss.Name, a.CallDate, r.RecruiterUserId
FROM dbo.CandidateApplications a
JOIN dbo.ScreeningStatuses ss ON ss.ScreeningStatusId = a.ScreeningStatusId
JOIN dbo.Requisitions r       ON r.RequisitionId = a.RequisitionId
WHERE a.ScreeningStatusId <> 1;

-- Latest stage move (past the initial 'Shortlisted')
INSERT INTO dbo.StatusHistory (ApplicationId, FieldName, OldValue, NewValue, ActionDate, ChangedBy)
SELECT a.ApplicationId, 'Stage', N'Shortlisted', ps.Name,
       CASE WHEN DATEADD(DAY, 2, a.CallDate) > @Today THEN @Today ELSE DATEADD(DAY, 2, a.CallDate) END,
       r.RecruiterUserId
FROM dbo.CandidateApplications a
JOIN dbo.PipelineStages ps ON ps.StageId = a.StageId
JOIN dbo.Requisitions r    ON r.RequisitionId = a.RequisitionId
WHERE a.StageId IS NOT NULL AND a.StageId <> 1;

/* ---------------- Interviews ----------------
   Round 1 exists from 'Interview Scheduled' (3) onward, Round 2 from stage 5, HR Round from stage 6.
   Feedback is filled for rounds the candidate has already passed. */
INSERT INTO dbo.Interviews (ApplicationId, StageId, ScheduledAt, Feedback, CreatedBy)
SELECT a.ApplicationId,
       rd.RoundStageId,
       DATEADD(HOUR, 11, CAST(DATEADD(DAY, rd.DayOffset, a.CallDate) AS DATETIME2(0))),
       CASE WHEN a.StageId > rd.RoundStageId THEN N'Cleared. Good fit for the role.' ELSE NULL END,
       r.RecruiterUserId
FROM dbo.CandidateApplications a
JOIN dbo.Requisitions r ON r.RequisitionId = a.RequisitionId
CROSS JOIN (VALUES (4, 3, 1), (5, 5, 3), (6, 6, 5)) AS rd (RoundStageId, MinStageId, DayOffset)
WHERE a.StageId BETWEEN rd.MinStageId AND 9;

/* ---------------- Remarks (running log) ---------------- */
INSERT INTO dbo.ApplicationRemarks (ApplicationId, RemarkText, CreatedBy) VALUES
    (4,  N'Asked to call back after 6 pm.', 2),
    (9,  N'Phone switched off; try tomorrow morning.', 3),
    (13, N'Strong SAP functional background; keen on Hyderabad.', 4),
    (14, N'Not looking for a change this quarter.', 4),
    (24, N'Call back on Monday.', 3);

/* ---------------- Daily KPI targets ---------------- */
INSERT INTO dbo.KpiTargets (RecruiterUserId, KpiCode, TargetValue)
SELECT u.UserId, t.KpiCode, t.TargetValue
FROM (VALUES
    (N'anil',  'CALLS', 40), (N'anil',  'CONNECT_RATE', 70), (N'anil',  'SHORTLISTED', 6), (N'anil',  'SCHEDULED', 4), (N'anil',  'SELECTED', 3), (N'anil',  'ONBOARDED', 2),
    (N'priya', 'CALLS', 40), (N'priya', 'CONNECT_RATE', 70), (N'priya', 'SHORTLISTED', 5), (N'priya', 'SCHEDULED', 4), (N'priya', 'SELECTED', 2), (N'priya', 'ONBOARDED', 1),
    (N'kiran', 'CALLS', 40), (N'kiran', 'CONNECT_RATE', 70), (N'kiran', 'SHORTLISTED', 3), (N'kiran', 'SCHEDULED', 2), (N'kiran', 'SELECTED', 2), (N'kiran', 'ONBOARDED', 1)
) AS t (Username, KpiCode, TargetValue)
JOIN dbo.Users u ON u.Username = t.Username;

COMMIT TRANSACTION;
GO

/* ---------------- Quick check ---------------- */
SELECT 'Users' AS TableName, COUNT(*) AS RowsLoaded FROM dbo.Users
UNION ALL SELECT 'Requisitions',          COUNT(*) FROM dbo.Requisitions
UNION ALL SELECT 'JobDescriptions',       COUNT(*) FROM dbo.JobDescriptions
UNION ALL SELECT 'RequisitionPostings',   COUNT(*) FROM dbo.RequisitionPostings
UNION ALL SELECT 'Documents',             COUNT(*) FROM dbo.Documents
UNION ALL SELECT 'Candidates',            COUNT(*) FROM dbo.Candidates
UNION ALL SELECT 'CandidateApplications', COUNT(*) FROM dbo.CandidateApplications
UNION ALL SELECT 'Interviews',            COUNT(*) FROM dbo.Interviews
UNION ALL SELECT 'ApplicationRemarks',    COUNT(*) FROM dbo.ApplicationRemarks
UNION ALL SELECT 'StatusHistory',         COUNT(*) FROM dbo.StatusHistory
UNION ALL SELECT 'KpiTargets',            COUNT(*) FROM dbo.KpiTargets;
GO

SET NOEXEC OFF;  -- re-enable execution for this session
GO
