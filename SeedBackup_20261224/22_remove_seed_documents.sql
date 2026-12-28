/* 22 - Hard-deletes ONLY the seed JD and resume document rows (StoredFileName seed-jd-req-* / seed-resume-*).
   Candidates, requisitions, job description text, applications, interviews, PAN documents and every
   file uploaded through the app are NOT touched. The 3 job descriptions that pointed at a seed JD file
   keep their text; only their file link (JdDocumentId) is cleared.
   Run script 21 first and save its backup. All or nothing: any error rolls everything back. */
SET NOCOUNT ON;
SET XACT_ABORT ON;
IF DB_NAME() <> N'ATS_Phase1_NK' BEGIN RAISERROR('Run this in ATS_Phase1_NK.', 16, 1); RETURN; END;

DECLARE @Seed TABLE (DocumentId INT PRIMARY KEY);
INSERT INTO @Seed (DocumentId)
SELECT DocumentId FROM dbo.Documents
WHERE DocType IN ('JD', 'Resume')
  AND (StoredFileName LIKE N'seed-jd-req-%' OR StoredFileName LIKE N'seed-resume-%');

IF EXISTS (SELECT 1 FROM dbo.AtsScoreRequests a JOIN @Seed s ON s.DocumentId = a.ResumeDocumentId)
BEGIN
    RAISERROR('Stopped: ATS score requests point at seed resumes. Nothing was changed. Send the output of script 21 section 3.', 16, 1);
    RETURN;
END;

DECLARE @n INT = (SELECT COUNT(*) FROM @Seed);
IF @n > 51 BEGIN RAISERROR('Stopped: more than 51 seed rows found. Nothing was changed.', 16, 1); RETURN; END;

BEGIN TRAN;
    UPDATE j SET JdDocumentId = NULL
    FROM dbo.JobDescriptions j JOIN @Seed s ON s.DocumentId = j.JdDocumentId;
    PRINT CONCAT('Job descriptions unlinked from a seed file: ', @@ROWCOUNT);

    DELETE d FROM dbo.Documents d JOIN @Seed s ON s.DocumentId = d.DocumentId;
    PRINT CONCAT('Seed document rows deleted: ', @@ROWCOUNT, ' (expected ', @n, ')');
COMMIT;

SELECT DocType, COUNT(*) AS RowsLeft FROM dbo.Documents GROUP BY DocType;
SELECT COUNT(*) AS SeedRowsLeft FROM dbo.Documents WHERE StoredFileName LIKE N'seed-jd-req-%' OR StoredFileName LIKE N'seed-resume-%';
