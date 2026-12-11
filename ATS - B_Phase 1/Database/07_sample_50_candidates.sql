/* =====================================================================
   ATS Phase 1 - 50 sample candidates (development and test ONLY)
   Fills every screen with data: Screening & Calling, every Interview Pipeline stage,
   interviews with feedback, Status tracker, dashboard (calls today), remarks.

   Run after 01-06 (needs users and at least one open requisition, e.g. from 03_sample_data.sql).
   The 50 candidates are shared round-robin across all open / on-hold requisitions
   (with the 5 sample requisitions: 10 each), owned by each requisition's recruiter.
   Safe to run again: it first removes the candidates it added before (mobiles 9701000001-050).

   What you get:
     15 pending screening  - Not called 5, Call back 3, Not reachable 3, Interested 2, Connected 2
     30 shortlisted        - Shortlisted 4, Schedule Interview 4, Interview Scheduled 4, Round 1 4,
                             Round 2 3, HR Round 3, Selected 3, Offered 3, Joined 2
      5 rejected           - Not interested 3, rejected after the call 2
     8 calls dated today (dashboard "Calls today"), 3 freshers (0 yrs, no CTC).
   ===================================================================== */
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO
/* Runs in the CURRENT database. In SSMS, select your ATS database (e.g. ATS_Local_NK) first. */
IF DB_NAME() IN (N'master', N'model', N'msdb', N'tempdb')
BEGIN
    RAISERROR('Select your ATS database (e.g. ATS_Local_NK) before running this script. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END;
GO
IF NOT EXISTS (SELECT 1 FROM dbo.Requisitions WHERE IsDeleted = 0 AND Status <> 'Closed')
BEGIN
    RAISERROR('No open requisition found. Run 03_sample_data.sql (or add a requisition) first. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END;
GO
BEGIN TRANSACTION;

DECLARE @Today DATE = CAST(SWITCHOFFSET(SYSDATETIMEOFFSET(), '+05:30') AS DATE);  -- India date

/* ---------------- 1. Remove the candidates this script added earlier ---------------- */
DECLARE @OldCand TABLE (CandidateId INT PRIMARY KEY);
INSERT INTO @OldCand SELECT CandidateId FROM dbo.Candidates WHERE Mobile LIKE '9701000[0-9][0-9][0-9]';
DECLARE @OldApp TABLE (ApplicationId INT PRIMARY KEY);
INSERT INTO @OldApp SELECT ApplicationId FROM dbo.CandidateApplications WHERE CandidateId IN (SELECT CandidateId FROM @OldCand);

IF OBJECT_ID(N'dbo.AtsScoreRequests', N'U') IS NOT NULL AND EXISTS (SELECT 1 FROM @OldApp)
    EXEC sp_executesql N'DELETE FROM dbo.AtsScoreRequests
        WHERE ApplicationId IN (SELECT a.ApplicationId FROM dbo.CandidateApplications a
                                JOIN dbo.Candidates c ON c.CandidateId = a.CandidateId
                                WHERE c.Mobile LIKE ''9701000[0-9][0-9][0-9]'')';
DELETE FROM dbo.StatusHistory        WHERE ApplicationId IN (SELECT ApplicationId FROM @OldApp);
DELETE FROM dbo.Interviews           WHERE ApplicationId IN (SELECT ApplicationId FROM @OldApp);
DELETE FROM dbo.ApplicationRemarks   WHERE ApplicationId IN (SELECT ApplicationId FROM @OldApp);
DELETE FROM dbo.CandidateApplications WHERE ApplicationId IN (SELECT ApplicationId FROM @OldApp);
DELETE FROM dbo.Documents WHERE OwnerType = 'Candidate' AND OwnerId IN (SELECT CandidateId FROM @OldCand);
DELETE FROM dbo.Candidates           WHERE CandidateId IN (SELECT CandidateId FROM @OldCand);

/* ---------------- 2. The 50 candidates ----------------
   Call: 1 Not called, 2 Connected, 3 Not reachable, 4 Call back, 5 Interested, 6 Not interested
   Scr : 1 Pending, 2 Shortlisted, 3 Rejected
   Stg : 1 Shortlisted, 2 Schedule Interview, 3 Interview Scheduled, 4 Round 1, 5 Round 2, 6 HR Round,
         7 Selected, 8 Offered, 9 Joined, 10 Rejected (NULL while screening is Pending)
   CallOffset = days before today of the latest call (NULL = not called yet). */
DECLARE @Seed TABLE (
    Id INT PRIMARY KEY, FullName NVARCHAR(100), Mobile CHAR(10), Email NVARCHAR(254), Exp DECIMAL(4,1), Ctc DECIMAL(6,2),
    Location NVARCHAR(100), Qual NVARCHAR(100), SourceId TINYINT, CallStatusId TINYINT, ScreeningStatusId TINYINT,
    StageId TINYINT, CallOffset INT);

INSERT INTO @Seed (Id, FullName, Mobile, Email, Exp, Ctc, Location, Qual, SourceId, CallStatusId, ScreeningStatusId, StageId, CallOffset) VALUES
    ( 1, N'Aarav Sharma', '9701000001', N'aarav.sharma@mail.com', 8, 18.3, N'Mumbai', N'B.Sc', 4, 2, 2, 7, 17),
    ( 2, N'Aditi Rao', '9701000002', N'aditi.rao@mail.com', 2, 6.7, N'Pune', N'MCA', 5, 5, 2, 1, 4),
    ( 3, N'Akhil Reddy', '9701000003', N'akhil.reddy@mail.com', 3, 8.3, N'Pune', N'M.Sc', 4, 6, 3, 10, 5),
    ( 4, N'Ananya Iyer', '9701000004', N'ananya.iyer@mail.com', 4, 10.4, N'Chennai', N'B.Sc', 4, 5, 1, NULL, 0),
    ( 5, N'Arjun Nair', '9701000005', N'arjun.nair@mail.com', 3, 8.3, N'Hyderabad', N'B.Sc', 2, 6, 3, 10, 8),
    ( 6, N'Bhavana Kulkarni', '9701000006', N'bhavana.kulkarni@mail.com', 5, 13.0, N'Visakhapatnam', N'B.Sc', 4, 5, 2, 1, 5),
    ( 7, N'Chaitanya Varma', '9701000007', N'chaitanya.varma@mail.com', 0, NULL, N'Hyderabad', N'B.Sc', 5, 6, 3, 10, 5),
    ( 8, N'Charan Teja', '9701000008', N'charan.teja@mail.com', 1, 6.1, N'Pune', N'MCA', 2, 4, 1, NULL, 1),
    ( 9, N'Deepika Pillai', '9701000009', N'deepika.pillai@mail.com', 7, 15.7, N'Vijayawada', N'BBA', 4, 5, 2, 4, 10),
    (10, N'Dinesh Yadav', '9701000010', N'dinesh.yadav@mail.com', 5, 12.0, N'Hyderabad', N'B.Sc', 4, 2, 3, 10, 5),
    (11, N'Divya Bharathi', '9701000011', N'divya.bharathi@mail.com', 6, 15.1, N'Mumbai', N'BBA', 3, 3, 1, NULL, 0),
    (12, N'Ganesh Murthy', '9701000012', N'ganesh.murthy@mail.com', 5, 12.5, N'Hyderabad', N'M.Sc', 1, 2, 2, 8, 18),
    (13, N'Gayathri Devi', '9701000013', N'gayathri.devi@mail.com', 1, 5.1, N'Hyderabad', N'BBA', 3, 2, 2, 3, 8),
    (14, N'Harsha Vardhan', '9701000014', N'harsha.vardhan@mail.com', 2, 8.2, N'Mumbai', N'M.Sc', 3, 2, 2, 5, 14),
    (15, N'Ishita Bose', '9701000015', N'ishita.bose@mail.com', 3, 10.3, N'Hyderabad', N'M.Tech', 5, 2, 2, 3, 7),
    (16, N'Jagadeesh Goud', '9701000016', N'jagadeesh.goud@mail.com', 8, 17.3, N'Pune', N'BBA', 2, 2, 2, 7, 15),
    (17, N'Jyothi Lakshmi', '9701000017', N'jyothi.lakshmi@mail.com', 5, 11.5, N'Pune', N'MBA', 3, 1, 1, NULL, NULL),
    (18, N'Karan Malhotra', '9701000018', N'karan.malhotra@mail.com', 2, 7.7, N'Hyderabad', N'B.Com', 5, 5, 2, 1, 4),
    (19, N'Keerthi Suresh', '9701000019', N'keerthi.suresh@mail.com', 2, 8.7, N'Mumbai', N'B.Com', 3, 5, 2, 9, 19),
    (20, N'Kiran Kumar Ch', '9701000020', N'kiran.kumarch@mail.com', 1, 5.1, N'Chennai', N'M.Tech', 2, 1, 1, NULL, NULL),
    (21, N'Lavanya Reddy', '9701000021', N'lavanya.reddy@mail.com', 1, 5.6, N'Hyderabad', N'M.Sc', 5, 2, 2, 3, 7),
    (22, N'Madhav Joshi', '9701000022', N'madhav.joshi@mail.com', 2, 8.7, N'Hyderabad', N'M.Sc', 3, 3, 1, NULL, 0),
    (23, N'Manasa Rao', '9701000023', N'manasa.rao@mail.com', 0, NULL, N'Pune', N'BBA', 2, 2, 2, 6, 14),
    (24, N'Manoj Tiwari', '9701000024', N'manoj.tiwari@mail.com', 6, 13.6, N'Secunderabad', N'B.Com', 3, 5, 2, 1, 5),
    (25, N'Nikhil Chowdary', '9701000025', N'nikhil.chowdary@mail.com', 6, 14.6, N'Bengaluru', N'B.Sc', 1, 2, 2, 6, 13),
    (26, N'Nithya Menon', '9701000026', N'nithya.menon@mail.com', 4, 9.9, N'Mumbai', N'B.Sc', 1, 2, 2, 2, 6),
    (27, N'Pavan Kalyan', '9701000027', N'pavan.kalyan@mail.com', 2, 6.7, N'Bengaluru', N'MCA', 1, 1, 1, NULL, NULL),
    (28, N'Pallavi Desai', '9701000028', N'pallavi.desai@mail.com', 4, 9.9, N'Pune', N'M.Sc', 2, 5, 2, 9, 20),
    (29, N'Prakash Rao', '9701000029', N'prakash.rao@mail.com', 6, 13.6, N'Bengaluru', N'M.Sc', 5, 2, 2, 2, 8),
    (30, N'Pranavi Reddy', '9701000030', N'pranavi.reddy@mail.com', 5, 12.0, N'Hyderabad', N'BBA', 2, 3, 1, NULL, 0),
    (31, N'Rajesh Patil', '9701000031', N'rajesh.patil@mail.com', 5, 13.0, N'Hyderabad', N'MCA', 1, 2, 3, 10, 5),
    (32, N'Ramya Krishna', '9701000032', N'ramya.krishna@mail.com', 5, 12.5, N'Bengaluru', N'B.Sc', 2, 2, 2, 3, 7),
    (33, N'Rohit Saxena', '9701000033', N'rohit.saxena@mail.com', 6, 14.6, N'Secunderabad', N'MBA', 2, 2, 2, 5, 12),
    (34, N'Sahithi Varma', '9701000034', N'sahithi.varma@mail.com', 5, 12.0, N'Vijayawada', N'MCA', 1, 2, 2, 2, 5),
    (35, N'Sai Teja', '9701000035', N'sai.teja@mail.com', 8, 18.3, N'Hyderabad', N'B.Sc', 2, 5, 1, NULL, 0),
    (36, N'Sameera Begum', '9701000036', N'sameera.begum@mail.com', 5, 13.0, N'Bengaluru', N'BBA', 1, 5, 2, 4, 12),
    (37, N'Santosh Hegde', '9701000037', N'santosh.hegde@mail.com', 2, 8.2, N'Secunderabad', N'M.Tech', 5, 2, 2, 6, 13),
    (38, N'Shreya Ghosh', '9701000038', N'shreya.ghosh@mail.com', 5, 12.5, N'Visakhapatnam', N'M.Sc', 2, 5, 2, 4, 12),
    (39, N'Siddharth Jain', '9701000039', N'siddharth.jain@mail.com', 3, 9.3, N'Hyderabad', N'B.Tech', 4, 2, 1, NULL, 0),
    (40, N'Sindhu Priya', '9701000040', N'sindhu.priya@mail.com', 4, 9.9, N'Mumbai', N'M.Sc', 3, 2, 1, NULL, 0),
    (41, N'Srikanth Naidu', '9701000041', N'srikanth.naidu@mail.com', 0, NULL, N'Hyderabad', N'MCA', 5, 2, 2, 8, 18),
    (42, N'Sravani K', '9701000042', N'sravani.k@mail.com', 2, 6.7, N'Mumbai', N'MCA', 4, 1, 1, NULL, NULL),
    (43, N'Sunil Shetty', '9701000043', N'sunil.shetty@mail.com', 3, 9.8, N'Hyderabad', N'B.Sc', 3, 1, 1, NULL, NULL),
    (44, N'Swapna Mohan', '9701000044', N'swapna.mohan@mail.com', 7, 14.7, N'Secunderabad', N'B.Com', 2, 2, 2, 2, 5),
    (45, N'Tejaswini Rao', '9701000045', N'tejaswini.rao@mail.com', 3, 9.3, N'Pune', N'BBA', 2, 2, 2, 5, 12),
    (46, N'Uday Kiran', '9701000046', N'uday.kiran@mail.com', 8, 17.3, N'Chennai', N'MCA', 1, 4, 1, NULL, 1),
    (47, N'Varun Dhawan', '9701000047', N'varun.dhawan@mail.com', 5, 13.5, N'Hyderabad', N'B.Sc', 3, 5, 2, 4, 9),
    (48, N'Vasavi Latha', '9701000048', N'vasavi.latha@mail.com', 3, 8.8, N'Hyderabad', N'B.Sc', 2, 2, 2, 8, 19),
    (49, N'Venkatesh Prasad', '9701000049', N'venkatesh.prasad@mail.com', 3, 8.8, N'Visakhapatnam', N'M.Tech', 3, 2, 2, 7, 18),
    (50, N'Yamini Sharma', '9701000050', N'yamini.sharma@mail.com', 8, 18.3, N'Visakhapatnam', N'M.Tech', 4, 4, 1, NULL, 0);

/* Requisitions to share them across (open and on hold), in order */
DECLARE @Req TABLE (N INT IDENTITY(1,1) PRIMARY KEY, RequisitionId INT, RecruiterUserId INT);
INSERT INTO @Req (RequisitionId, RecruiterUserId)
SELECT RequisitionId, RecruiterUserId FROM dbo.Requisitions WHERE IsDeleted = 0 AND Status <> 'Closed' ORDER BY RequisitionId;
DECLARE @ReqCount INT = (SELECT COUNT(*) FROM @Req);

DECLARE @Plan TABLE (Id INT PRIMARY KEY, RequisitionId INT, RecruiterUserId INT, CallDate DATE);
INSERT INTO @Plan (Id, RequisitionId, RecruiterUserId, CallDate)
SELECT s.Id, r.RequisitionId, r.RecruiterUserId,
       CASE WHEN s.CallOffset IS NULL THEN NULL ELSE DATEADD(DAY, -s.CallOffset, @Today) END
FROM @Seed s
JOIN @Req r ON r.N = (s.Id - 1) % @ReqCount + 1;

/* Candidates (MERGE so the new CandidateId of each seed row can be captured) */
DECLARE @Map TABLE (Id INT PRIMARY KEY, CandidateId INT);
MERGE INTO dbo.Candidates AS t
USING (SELECT s.*, p.RecruiterUserId, p.CallDate FROM @Seed s JOIN @Plan p ON p.Id = s.Id) AS src
ON 1 = 0
WHEN NOT MATCHED THEN
    INSERT (FullName, Mobile, Email, ExperienceYrs, Location, Qualification, CtcLpa, SourceId, CreatedBy, CreatedOn)
    VALUES (src.FullName, src.Mobile, src.Email, src.Exp, src.Location, src.Qual, src.Ctc, src.SourceId, src.RecruiterUserId,
            DATEADD(HOUR, -3, CAST(DATEADD(DAY, -ISNULL(src.CallOffset, 0) - 1, @Today) AS DATETIME2(0))))
OUTPUT src.Id, inserted.CandidateId INTO @Map (Id, CandidateId);

/* Applications */
INSERT INTO dbo.CandidateApplications (CandidateId, RequisitionId, CallStatusId, CallDate, ScreeningStatusId, StageId, CreatedBy, CreatedOn)
SELECT m.CandidateId, p.RequisitionId, s.CallStatusId, p.CallDate, s.ScreeningStatusId, s.StageId, p.RecruiterUserId,
       DATEADD(HOUR, -3, CAST(DATEADD(DAY, -ISNULL(s.CallOffset, 0) - 1, @Today) AS DATETIME2(0)))
FROM @Seed s
JOIN @Plan p ON p.Id = s.Id
JOIN @Map  m ON m.Id = s.Id;

DECLARE @New TABLE (ApplicationId INT PRIMARY KEY, Id INT, RecruiterUserId INT, CallDate DATE, StageId TINYINT,
                    CallStatusId TINYINT, ScreeningStatusId TINYINT);
INSERT INTO @New
SELECT a.ApplicationId, s.Id, p.RecruiterUserId, p.CallDate, a.StageId, a.CallStatusId, a.ScreeningStatusId
FROM dbo.CandidateApplications a
JOIN @Map  m ON m.CandidateId = a.CandidateId
JOIN @Seed s ON s.Id = m.Id
JOIN @Plan p ON p.Id = s.Id AND p.RequisitionId = a.RequisitionId;

/* ---------------- 3. Status history (audit trail + daily KPIs) ---------------- */
INSERT INTO dbo.StatusHistory (ApplicationId, FieldName, OldValue, NewValue, ActionDate, ChangedBy)
SELECT n.ApplicationId, 'Call', N'Not called', cs.Name, n.CallDate, n.RecruiterUserId
FROM @New n JOIN dbo.CallStatuses cs ON cs.CallStatusId = n.CallStatusId
WHERE n.CallStatusId <> 1;

INSERT INTO dbo.StatusHistory (ApplicationId, FieldName, OldValue, NewValue, ActionDate, ChangedBy)
SELECT n.ApplicationId, 'Screening', N'Pending', ss.Name, n.CallDate, n.RecruiterUserId
FROM @New n JOIN dbo.ScreeningStatuses ss ON ss.ScreeningStatusId = n.ScreeningStatusId
WHERE n.ScreeningStatusId <> 1;

INSERT INTO dbo.StatusHistory (ApplicationId, FieldName, OldValue, NewValue, ActionDate, ChangedBy)
SELECT n.ApplicationId, 'Stage', N'Shortlisted', ps.Name,
       CASE WHEN DATEADD(DAY, 2, n.CallDate) > @Today THEN @Today ELSE DATEADD(DAY, 2, n.CallDate) END,
       n.RecruiterUserId
FROM @New n JOIN dbo.PipelineStages ps ON ps.StageId = n.StageId
WHERE n.StageId IS NOT NULL AND n.StageId <> 1;

/* ---------------- 4. Interviews ----------------
   Round 1 from 'Interview Scheduled' onward (upcoming for that stage), Round 2 from stage 5, HR Round from stage 6.
   Rounds already passed get feedback. */
INSERT INTO dbo.Interviews (ApplicationId, StageId, ScheduledAt, Feedback, CreatedBy)
SELECT n.ApplicationId,
       rd.RoundStageId,
       DATEADD(HOUR, 10 + n.Id % 6,
           CAST(CASE WHEN n.StageId = 3 THEN DATEADD(DAY, 1 + n.Id % 3, @Today)
                     ELSE DATEADD(DAY, rd.DayOffset, n.CallDate) END AS DATETIME2(0))),
       CASE WHEN n.StageId > rd.RoundStageId
            THEN CASE n.Id % 3 WHEN 0 THEN N'Cleared. Strong on the core skills.'
                               WHEN 1 THEN N'Cleared. Good communication; fits the team.'
                               ELSE N'Cleared. Solid hands-on experience.' END
            ELSE NULL END,
       n.RecruiterUserId
FROM @New n
CROSS JOIN (VALUES (4, 3, 1), (5, 5, 3), (6, 6, 5)) AS rd (RoundStageId, MinStageId, DayOffset)
WHERE n.StageId BETWEEN rd.MinStageId AND 9;

/* ---------------- 5. Remarks for candidates still being called / not taken forward ---------------- */
INSERT INTO dbo.ApplicationRemarks (ApplicationId, RemarkText, CreatedBy)
SELECT n.ApplicationId,
       CASE n.CallStatusId
            WHEN 3 THEN N'Phone switched off; try again tomorrow morning.'
            WHEN 4 THEN N'Asked to call back after 6 pm.'
            WHEN 5 THEN N'Interested; resume under review.'
            WHEN 6 THEN N'Not looking for a change this quarter.'
            ELSE N'Spoke to the candidate; screening pending.' END,
       n.RecruiterUserId
FROM @New n
WHERE n.ScreeningStatusId = 1 AND n.CallStatusId <> 1
   OR n.CallStatusId = 6;

COMMIT TRANSACTION;
GO

/* ---------------- Quick check ---------------- */
SELECT ISNULL(ps.Name, N'(screening pending)') AS Stage, COUNT(*) AS Candidates
FROM dbo.CandidateApplications a
JOIN dbo.Candidates c ON c.CandidateId = a.CandidateId
LEFT JOIN dbo.PipelineStages ps ON ps.StageId = a.StageId
WHERE c.Mobile LIKE '9701000[0-9][0-9][0-9]'
GROUP BY ps.Name, ps.SortOrder
ORDER BY ISNULL(ps.SortOrder, 0);

SELECT r.ReqCode, u.FullName AS Recruiter, COUNT(*) AS NewCandidates
FROM dbo.CandidateApplications a
JOIN dbo.Candidates c   ON c.CandidateId = a.CandidateId
JOIN dbo.Requisitions r ON r.RequisitionId = a.RequisitionId
JOIN dbo.Users u        ON u.UserId = r.RecruiterUserId
WHERE c.Mobile LIKE '9701000[0-9][0-9][0-9]'
GROUP BY r.ReqCode, u.FullName
ORDER BY r.ReqCode;
GO

SET NOEXEC OFF;
GO
