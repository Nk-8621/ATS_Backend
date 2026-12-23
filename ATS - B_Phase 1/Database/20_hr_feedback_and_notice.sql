/* =====================================================================
   ATS Phase 1 - HR walkthrough changes, 23 Dec (ATS_Phase1_NK only). Run after 19. Safe to run more than once.
   Nothing is deleted from candidate or interview data.
     1. Feedback recommendations: Strongly Recommend / Recommend / Not Recommend (HR's form).
        dbo.Interviews.Outcome and dbo.InterviewScorecards.Recommendation widened VARCHAR(15) -> VARCHAR(20)
        ("Strongly Recommend" is 18 letters); their CHECK constraints allow the 3 new values and keep the
        4 old ones, so feedback already given stays as it was.
     2. Feedback criteria: HR's 6 criteria for every round type (dbo.EvaluationCriteria is a reference list;
        old scorecards keep their own criteria names in dbo.ScorecardRatings, so nothing there changes).
        Technical and Client rounds also rate the JD's key skills (done in the app, no rows here).
     3. dbo.Candidates.LastWorkingDay (DATE NULL): for candidates whose notice period is "In notice period".
     4. dbo.CandidateApplications.SubmittedToClientOn (DATE NULL): the day the profile was sent to the client
        (also after internal Round 1 or Round 2, agreed 23 Dec).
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

/* ---------- 1. Recommendations ---------- */
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Interviews_Outcome' AND parent_object_id = OBJECT_ID(N'dbo.Interviews'))
    ALTER TABLE dbo.Interviews DROP CONSTRAINT CK_Interviews_Outcome;
ALTER TABLE dbo.Interviews ALTER COLUMN Outcome VARCHAR(20) NULL;
ALTER TABLE dbo.Interviews ADD CONSTRAINT CK_Interviews_Outcome CHECK (Outcome IN
    ('Strongly Recommend', 'Recommend', 'Not Recommend', 'Selected', 'Further round', 'On hold', 'Rejected'));

IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Scorecards_Rec' AND parent_object_id = OBJECT_ID(N'dbo.InterviewScorecards'))
    ALTER TABLE dbo.InterviewScorecards DROP CONSTRAINT CK_Scorecards_Rec;
ALTER TABLE dbo.InterviewScorecards ALTER COLUMN Recommendation VARCHAR(20) NOT NULL;
ALTER TABLE dbo.InterviewScorecards ADD CONSTRAINT CK_Scorecards_Rec CHECK (Recommendation IN
    ('Strongly Recommend', 'Recommend', 'Not Recommend', 'Selected', 'Further round', 'On hold', 'Rejected'));

/* ---------- 2. Criteria: HR's 6 for every round type ---------- */
DELETE FROM dbo.EvaluationCriteria;
INSERT INTO dbo.EvaluationCriteria (RoundType, Name, Hint, IsRoleSpecific, SortOrder)
SELECT r.RoundType, c.Name, c.Hint, 0, c.SortOrder
  FROM (VALUES ('Technical'), ('Managerial'), ('HR'), ('Client')) AS r (RoundType)
 CROSS JOIN (VALUES
    (N'Subject Knowledge',    N'Depth of technical/domain knowledge, accuracy, and problem-solving ability', 1),
    (N'Communication Skills', N'Clarity of expression, listening skills, and articulation of ideas', 2),
    (N'Presentation',         N'Structure, coherence, and effectiveness of conveying information', 3),
    (N'Behavioral Skills',    N'Teamwork orientation, adaptability, and interpersonal conduct', 4),
    (N'Attitude',             N'Enthusiasm, willingness to learn, and professionalism shown during discussion', 5),
    (N'Body Language',        N'Confidence, eye contact, posture, and overall non-verbal cues', 6)
 ) AS c (Name, Hint, SortOrder);

COMMIT TRANSACTION;
GO

/* ---------- 3. Last working day ---------- */
IF COL_LENGTH('dbo.Candidates', 'LastWorkingDay') IS NULL
    ALTER TABLE dbo.Candidates ADD LastWorkingDay DATE NULL;
GO

/* ---------- 4. Day the profile was sent to the client ---------- */
IF COL_LENGTH('dbo.CandidateApplications', 'SubmittedToClientOn') IS NULL
    ALTER TABLE dbo.CandidateApplications ADD SubmittedToClientOn DATE NULL;
GO

-- Check
SELECT RoundType, COUNT(*) AS Criteria FROM dbo.EvaluationCriteria GROUP BY RoundType;   -- 6 each
SELECT COL_LENGTH('dbo.Interviews', 'Outcome') AS OutcomeLength,                          -- 20
       COL_LENGTH('dbo.InterviewScorecards', 'Recommendation') AS RecommendationLength,     -- 20
       COL_LENGTH('dbo.Candidates', 'LastWorkingDay') AS LastWorkingDayBytes;               -- 3
GO
SET NOEXEC OFF;
GO
