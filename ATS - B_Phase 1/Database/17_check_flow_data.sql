/* =====================================================================
   ATS Phase 1 - find pipeline data that breaks the agreed flow (ATS_Phase1_NK only)
   READ ONLY: this script changes nothing. Run after 16.
   Agreed flow (23 Dec):
     - Booking a round moves the candidate to that round's stage, so a candidate is never behind a round
       that is booked (e.g. at Interview Schedule while Round 1 is booked).
     - A round stage (Round 1 / Client Round 1 / Round 2 / Client Round 2 / HR Round) is reached by booking it.
     - Selected comes only after the HR Round is completed.
     - Only one of a round and its client pair is booked.
     - Client Submitted / client rounds record which client the profile went to.
   Column "WhatHappens": "Fixed by script 18" = 18 corrects it; "Needs your decision" = 18 leaves it alone.
   ===================================================================== */
SET NOCOUNT ON;
GO
IF DB_NAME() <> N'ATS_Phase1_NK'
BEGIN
    RAISERROR('Run this script in the ATS_Phase1_NK database.', 16, 1);
    SET NOEXEC ON;
END;
GO

IF OBJECT_ID('tempdb..#flow') IS NOT NULL DROP TABLE #flow;
CREATE TABLE #flow (Problem NVARCHAR(60), Candidate NVARCHAR(150), Requisition NVARCHAR(30), CurrentStage NVARCHAR(30),
                    Detail NVARCHAR(200), WhatHappens NVARCHAR(30), ApplicationId INT);

;WITH app AS (
    SELECT a.ApplicationId, c.FullName, r.ReqCode, a.StageId, s.Name AS StageName, s.SortOrder
      FROM dbo.CandidateApplications a
      JOIN dbo.Candidates c      ON c.CandidateId = a.CandidateId
      JOIN dbo.Requisitions r    ON r.RequisitionId = a.RequisitionId
      JOIN dbo.PipelineStages s  ON s.StageId = a.StageId
     WHERE a.IsActive = 1),
booked AS (   -- active interviews (the app ignores Cancelled / NoShow)
    SELECT i.ApplicationId, i.StageId, s.Name AS RoundName, s.SortOrder, i.Status, i.Outcome, i.ScheduledAt
      FROM dbo.Interviews i JOIN dbo.PipelineStages s ON s.StageId = i.StageId
     WHERE i.Status IN ('Scheduled', 'Held', 'Completed'))
INSERT INTO #flow
-- 1. Behind a round that is already booked (the case in the screenshot)
SELECT N'Behind a booked round', a.FullName, a.ReqCode, a.StageName,
       CONCAT(t.RoundName, N' is booked (', t.Status, N') - should be at ', t.RoundName),
       N'Fixed by script 18', a.ApplicationId
  FROM app a
 CROSS APPLY (SELECT TOP (1) b.RoundName, b.Status, b.SortOrder FROM booked b
               WHERE b.ApplicationId = a.ApplicationId ORDER BY b.SortOrder DESC, b.ScheduledAt DESC) t
 WHERE a.StageId IN (1, 2, 3, 11, 4, 12, 5, 13) AND t.SortOrder > a.SortOrder
UNION ALL
-- 2. At a round stage that was never booked (no interview of any status for it)
SELECT N'At a round that was never booked', a.FullName, a.ReqCode, a.StageName,
       N'No interview was ever booked for this round - moves back to the last booked round, or to Interview Schedule / Client Submitted',
       N'Fixed by script 18', a.ApplicationId
  FROM app a
 WHERE a.StageId IN (4, 12, 5, 13, 6)
   AND NOT EXISTS (SELECT 1 FROM dbo.Interviews i WHERE i.ApplicationId = a.ApplicationId AND i.StageId = a.StageId)
UNION ALL
-- 3. Selected / Offered / Joined without a completed HR Round
SELECT N'Selected or later without HR Round', a.FullName, a.ReqCode, a.StageName,
       N'No completed HR Round',
       N'Needs your decision', a.ApplicationId
  FROM app a
 WHERE a.StageId IN (7, 8, 9)
   AND NOT EXISTS (SELECT 1 FROM booked b WHERE b.ApplicationId = a.ApplicationId AND b.StageId = 6 AND b.Status = 'Completed')
UNION ALL
-- 4. An earlier round still open (Scheduled / Held) while the candidate is further on, or Rejected
SELECT CASE WHEN a.StageId = 10 THEN N'Rejected but an interview is still open' ELSE N'Earlier round still open' END,
       a.FullName, a.ReqCode, a.StageName,
       CONCAT(b.RoundName, N' is still ', b.Status, N' (', FORMAT(b.ScheduledAt, 'dd MMM yyyy HH:mm'), N')'),
       N'Needs your decision', a.ApplicationId
  FROM app a JOIN booked b ON b.ApplicationId = a.ApplicationId
 WHERE b.Status IN ('Scheduled', 'Held') AND (a.StageId = 10 OR b.SortOrder < a.SortOrder)
UNION ALL
-- 5. A round and its client pair both booked
SELECT N'Round and client round both booked', a.FullName, a.ReqCode, a.StageName,
       CONCAT(b1.RoundName, N' and ', b2.RoundName, N' are both booked'),
       N'Needs your decision', a.ApplicationId
  FROM app a
  JOIN booked b1 ON b1.ApplicationId = a.ApplicationId AND b1.StageId IN (4, 5)
  JOIN booked b2 ON b2.ApplicationId = a.ApplicationId AND b2.StageId = b1.StageId + 8;   -- 4 <-> 12, 5 <-> 13

-- 6. Client Submitted / client rounds without a client name (needs script 16)
IF COL_LENGTH('dbo.CandidateApplications', 'SubmittedToClient') IS NULL
    INSERT INTO #flow VALUES (N'Script 16 not run', N'-', N'-', N'-', N'Run 16_submitted_to_client.sql first', N'Run script 16', NULL);
ELSE
    EXEC (N'
    INSERT INTO #flow
    SELECT N''Client stage without client name'', c.FullName, r.ReqCode, s.Name,
           CASE WHEN r.ClientName IS NULL THEN N''Requisition has no client name either'' ELSE CONCAT(N''Will be set to '', r.ClientName, N'' (from the requisition)'') END,
           CASE WHEN r.ClientName IS NULL THEN N''Needs your decision'' ELSE N''Fixed by script 18'' END, a.ApplicationId
      FROM dbo.CandidateApplications a
      JOIN dbo.Candidates c     ON c.CandidateId = a.CandidateId
      JOIN dbo.Requisitions r   ON r.RequisitionId = a.RequisitionId
      JOIN dbo.PipelineStages s ON s.StageId = a.StageId
     WHERE a.IsActive = 1 AND a.StageId IN (11, 12, 13) AND NULLIF(LTRIM(RTRIM(a.SubmittedToClient)), N'''') IS NULL;');

SELECT Problem, COUNT(*) AS Candidates, MAX(WhatHappens) AS WhatHappens FROM #flow GROUP BY Problem ORDER BY MAX(WhatHappens), Problem;
SELECT Problem, Candidate, Requisition, CurrentStage, Detail, WhatHappens, ApplicationId FROM #flow ORDER BY WhatHappens, Problem, Candidate;
DROP TABLE #flow;
GO
SET NOEXEC OFF;
GO
