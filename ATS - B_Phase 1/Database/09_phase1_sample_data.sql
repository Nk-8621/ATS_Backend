/* =====================================================================
   ATS Phase 1 (new design) - sample data for ATS_Phase1_NK (development and test ONLY)
   Run after 08_phase1_schema.sql. Safe to run more than once.
     - 9 interview panel members
     - candidate company / expected CTC / notice period for the sample candidates
     - round type, mode, panel and scorecards for the sample interviews from 07
   ===================================================================== */
SET NOCOUNT ON;
GO
IF DB_NAME() <> N'ATS_Phase1_NK'
BEGIN
    RAISERROR('Run this script in the ATS_Phase1_NK database. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END;
GO

MERGE dbo.Interviewers AS t
USING (VALUES
    (N'Rahul Verma',  N'SAP HCM Lead',              N'SAP Practice',     N'rahul.verma@example.com'),
    (N'Vikram Menon', N'SuccessFactors Architect',  N'SAP Practice',     N'vikram.menon@example.com'),
    (N'Deepa Nair',   N'Delivery Manager',          N'SAP Practice',     N'deepa.nair@example.com'),
    (N'Arvind Rao',   N'Data Architect',            N'Data & Analytics', N'arvind.rao@example.com'),
    (N'Meera Iyer',   N'BI Lead',                   N'Data & Analytics', N'meera.iyer@example.com'),
    (N'Sanjay Gupta', N'Practice Head, Consulting', N'Consulting',       N'sanjay.gupta@example.com'),
    (N'Kavitha S',    N'QA Lead',                   N'Engineering',      N'kavitha.s@example.com'),
    (N'Neha Joshi',   N'HR Business Partner',       N'People',           N'neha.joshi@example.com')
) AS s (FullName, Title, Department, Email)
ON t.Email = s.Email
WHEN NOT MATCHED THEN INSERT (FullName, Title, Department, Email) VALUES (s.FullName, s.Title, s.Department, s.Email);
/* The HR Manager also sits on HR rounds. */
IF NOT EXISTS (SELECT 1 FROM dbo.Interviewers WHERE UserId = 1)
    INSERT INTO dbo.Interviewers (FullName, Title, Department, Email, UserId)
    SELECT FullName, N'HR Manager', N'People', Email, UserId FROM dbo.Users WHERE UserId = 1;
GO

/* Candidate details shown on the profile and offer cards */
UPDATE c SET
    CurrentCompany = CHOOSE(c.CandidateId % 8 + 1, N'Infosys', N'TCS', N'Wipro', N'Accenture', N'Deloitte', N'Capgemini', N'Cognizant', N'LTIMindtree'),
    ExpectedCtcLpa = CASE WHEN c.CtcLpa IS NULL THEN NULL ELSE ROUND(c.CtcLpa * (1.2 + (c.CandidateId % 3) * 0.05), 1) END,
    NoticePeriod   = CHOOSE(c.CandidateId % 5 + 1, N'Immediate', N'15 days', N'30 days', N'45 days', N'60 days')
FROM dbo.Candidates c
WHERE c.CurrentCompany IS NULL;
GO

/* Interview details for the sample interviews */
UPDATE i SET
    RoundType     = CASE i.StageId WHEN 4 THEN 'Technical' WHEN 5 THEN 'Managerial' ELSE 'HR' END,
    DurationMin   = CASE i.StageId WHEN 4 THEN 45 WHEN 5 THEN 60 ELSE 30 END,
    Mode          = CASE WHEN i.StageId = 6 AND i.InterviewId % 2 = 0 THEN 'Telephonic' WHEN i.StageId = 5 AND i.InterviewId % 3 = 0 THEN 'Offline' ELSE 'Online' END,
    Platform      = CHOOSE(i.InterviewId % 3 + 1, N'Microsoft Teams', N'Google Meet', N'Zoom'),
    MeetingLink   = N'https://teams.microsoft.com/l/meetup-join/sample-' + CAST(i.InterviewId AS NVARCHAR(10)),
    Location      = N'Hyderabad office · Meeting room 3',
    ContactPhone  = c.Mobile,
    CandidateNote = N'Please keep your laptop ready; there may be a short hands-on exercise.',
    Status        = CASE WHEN i.Feedback IS NOT NULL THEN 'Completed' ELSE 'Scheduled' END,
    Outcome       = CASE WHEN i.Feedback IS NULL THEN NULL WHEN i.StageId = 6 THEN 'Selected' ELSE 'Further round' END
FROM dbo.Interviews i
JOIN dbo.CandidateApplications a ON a.ApplicationId = i.ApplicationId
JOIN dbo.Candidates c ON c.CandidateId = a.CandidateId
WHERE NOT EXISTS (SELECT 1 FROM dbo.InterviewPanelMembers p WHERE p.InterviewId = i.InterviewId);
GO

/* Panel: technical rounds 2 people, other rounds 1 */
INSERT INTO dbo.InterviewPanelMembers (InterviewId, InterviewerId, IsLead)
SELECT i.InterviewId, iv.InterviewerId, CASE WHEN iv.rn = 1 THEN 1 ELSE 0 END
FROM dbo.Interviews i
CROSS APPLY (
    SELECT TOP (CASE WHEN i.StageId = 4 THEN 2 ELSE 1 END) x.InterviewerId, ROW_NUMBER() OVER (ORDER BY x.InterviewerId) AS rn
    FROM dbo.Interviewers x
    WHERE (i.StageId = 6 AND x.Department = N'People')
       OR (i.StageId <> 6 AND x.Department <> N'People' AND (x.InterviewerId + i.InterviewId) % 3 = 0)
    ORDER BY x.InterviewerId
) iv
WHERE NOT EXISTS (SELECT 1 FROM dbo.InterviewPanelMembers p WHERE p.InterviewId = i.InterviewId);
GO

/* Scorecards for interviews that already have feedback */
INSERT INTO dbo.InterviewScorecards (InterviewId, InterviewerId, OverallRating, Recommendation, Strengths, Improvements, Comments, RecordedBy, RecordedOn)
SELECT p.InterviewId, p.InterviewerId, 3 + (p.InterviewId + p.InterviewerId) % 3,
       CASE WHEN i.StageId = 6 THEN 'Selected' ELSE 'Further round' END,
       N'Strong fundamentals and clear examples from recent projects.',
       N'Could go deeper on integration topics.',
       ISNULL(i.Feedback, N'Recommend moving ahead.'),
       i.CreatedBy, DATEADD(HOUR, 2, i.ScheduledAt)
FROM dbo.InterviewPanelMembers p
JOIN dbo.Interviews i ON i.InterviewId = p.InterviewId
WHERE i.Feedback IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM dbo.InterviewScorecards s WHERE s.InterviewId = p.InterviewId AND s.InterviewerId = p.InterviewerId);

INSERT INTO dbo.ScorecardRatings (ScorecardId, Criterion, IsRoleSpecific, Rating)
SELECT s.ScorecardId, c.Name, c.IsRoleSpecific, CASE WHEN s.OverallRating < 4 THEN s.OverallRating ELSE 4 END
FROM dbo.InterviewScorecards s
JOIN dbo.Interviews i ON i.InterviewId = s.InterviewId
JOIN dbo.EvaluationCriteria c ON c.RoundType = i.RoundType
WHERE NOT EXISTS (SELECT 1 FROM dbo.ScorecardRatings r WHERE r.ScorecardId = s.ScorecardId);

INSERT INTO dbo.InterviewEvents (InterviewId, EventType, Details, CreatedBy, CreatedOn)
SELECT i.InterviewId, 'Scheduled', N'Scheduled for ' + FORMAT(i.ScheduledAt, 'dd MMM yyyy, HH:mm'), i.CreatedBy, i.CreatedOn
FROM dbo.Interviews i
WHERE NOT EXISTS (SELECT 1 FROM dbo.InterviewEvents e WHERE e.InterviewId = i.InterviewId);
GO
PRINT '09_phase1_sample_data.sql completed.';
GO
