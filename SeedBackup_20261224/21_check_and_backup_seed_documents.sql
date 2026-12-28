/* 21 - READ ONLY. Lists the seed JD/resume document rows and everything that points at them,
   and prints a backup of those rows as INSERT statements.
   Run in ATS_Phase1_NK. In SSMS: Query > Results To > Results to Text, run, then File > Save Results As
   (e.g. seed_documents_backup_PC.sql / seed_documents_backup_SERVER.sql). Changes nothing. */
SET NOCOUNT ON;
IF DB_NAME() <> N'ATS_Phase1_NK' BEGIN RAISERROR('Run this in ATS_Phase1_NK.', 16, 1); RETURN; END;

DECLARE @Seed TABLE (DocumentId INT PRIMARY KEY);
INSERT INTO @Seed (DocumentId)
SELECT DocumentId FROM dbo.Documents
WHERE DocType IN ('JD', 'Resume')
  AND (StoredFileName LIKE N'seed-jd-req-%' OR StoredFileName LIKE N'seed-resume-%');

PRINT '--- 1. Seed document rows to be removed (expected: 3 JD + 48 Resume = 51) ---';
SELECT d.DocType, COUNT(*) AS Rows FROM dbo.Documents d JOIN @Seed s ON s.DocumentId = d.DocumentId GROUP BY d.DocType;
SELECT d.DocumentId, d.OwnerType, d.OwnerId, d.DocType, d.OriginalFileName, d.StoredFileName, d.IsDeleted
FROM dbo.Documents d JOIN @Seed s ON s.DocumentId = d.DocumentId ORDER BY d.DocumentId;

PRINT '--- 2. Job descriptions linked to a seed JD file (link will be cleared, JD text is kept) ---';
SELECT j.JobDescriptionId, j.RequisitionId, j.JdDocumentId FROM dbo.JobDescriptions j JOIN @Seed s ON s.DocumentId = j.JdDocumentId;

PRINT '--- 3. ATS score requests on a seed resume (must be 0, otherwise script 22 stops) ---';
SELECT a.* FROM dbo.AtsScoreRequests a JOIN @Seed s ON s.DocumentId = a.ResumeDocumentId;

PRINT '--- 4. Rows that stay (not seed): non-seed JD/Resume uploads and all PAN documents ---';
SELECT DocType, COUNT(*) AS Rows FROM dbo.Documents d
WHERE NOT EXISTS (SELECT 1 FROM @Seed s WHERE s.DocumentId = d.DocumentId) GROUP BY DocType;

PRINT '--- 5. BACKUP: copy everything below this line into a .sql file ---';
PRINT 'SET IDENTITY_INSERT dbo.Documents ON;';
SELECT 'INSERT INTO dbo.Documents (DocumentId, OwnerType, OwnerId, DocType, OriginalFileName, StoredFileName, ContentType, SizeBytes, IsDeleted, UploadedBy, UploadedOn) VALUES ('
     + CAST(d.DocumentId AS varchar(10)) + ', '''
     + d.OwnerType + ''', ' + CAST(d.OwnerId AS varchar(10)) + ', ''' + d.DocType + ''', N'''
     + REPLACE(d.OriginalFileName, '''', '''''') + ''', N''' + REPLACE(d.StoredFileName, '''', '''''') + ''', '''
     + d.ContentType + ''', ' + CAST(d.SizeBytes AS varchar(20)) + ', ' + CAST(CAST(d.IsDeleted AS int) AS varchar(1)) + ', '
     + CAST(d.UploadedBy AS varchar(10)) + ', ''' + CONVERT(varchar(33), d.UploadedOn, 126) + ''');' AS BackupSql
FROM dbo.Documents d JOIN @Seed s ON s.DocumentId = d.DocumentId ORDER BY d.DocumentId;
PRINT 'SET IDENTITY_INSERT dbo.Documents OFF;';
SELECT 'UPDATE dbo.JobDescriptions SET JdDocumentId = ' + CAST(j.JdDocumentId AS varchar(10))
     + ' WHERE JobDescriptionId = ' + CAST(j.JobDescriptionId AS varchar(10)) + ';' AS BackupSql
FROM dbo.JobDescriptions j JOIN @Seed s ON s.DocumentId = j.JdDocumentId;
