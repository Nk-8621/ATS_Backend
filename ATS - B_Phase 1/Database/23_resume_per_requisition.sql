/* =====================================================================
   ATS Phase 1 - One resume per requisition, 30 Dec (ATS_Phase1_NK only). Run after 20. Safe to run more than once (each step checks first).
   Only adds things: nothing is changed or deleted in existing rows, columns or constraints.
   (21 and 22 are the seed-document scripts in SeedBackup_20261224.)

   A candidate can apply to several requisitions with a different resume for each (e.g. one resume for SAP HCM,
   another for Payroll). From now on a resume is uploaded for one application (candidate + requisition):
     dbo.Documents.ApplicationId (INT NULL) -> dbo.CandidateApplications.ApplicationId
       - set only on resumes uploaded from now on;
       - NULL on older resumes and on every PAN copy and JD (PAN stays per candidate).
   The app shows, downloads and scores the requisition's own resume; when a requisition has none yet,
   it uses the candidate's older resume (ApplicationId NULL), so existing data keeps working as it is.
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

/* ---------- 1. Column ---------- */
IF COL_LENGTH(N'dbo.Documents', N'ApplicationId') IS NULL
    ALTER TABLE dbo.Documents ADD ApplicationId INT NULL;
GO

/* ---------- 2. Foreign key: the application must exist ---------- */
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Documents_Application' AND parent_object_id = OBJECT_ID(N'dbo.Documents'))
    ALTER TABLE dbo.Documents WITH CHECK
        ADD CONSTRAINT FK_Documents_Application FOREIGN KEY (ApplicationId) REFERENCES dbo.CandidateApplications (ApplicationId);
GO

/* ---------- 3. Only a candidate's resume can belong to an application ---------- */
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Documents_ApplicationResume' AND parent_object_id = OBJECT_ID(N'dbo.Documents'))
    ALTER TABLE dbo.Documents WITH CHECK
        ADD CONSTRAINT CK_Documents_ApplicationResume CHECK (ApplicationId IS NULL OR (OwnerType = 'Candidate' AND DocType = 'Resume'));
GO

/* ---------- 4. Index for "this application's current resume" ---------- */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Documents_Application' AND object_id = OBJECT_ID(N'dbo.Documents'))
    CREATE NONCLUSTERED INDEX IX_Documents_Application ON dbo.Documents (ApplicationId) INCLUDE (IsDeleted)
        WHERE ApplicationId IS NOT NULL;
GO

/* ---------- Check ---------- */
SELECT
    (SELECT COUNT(*) FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Documents') AND name = N'ApplicationId') AS ApplicationIdColumn,
    (SELECT COUNT(*) FROM sys.foreign_keys WHERE name = N'FK_Documents_Application') AS ForeignKey,
    (SELECT COUNT(*) FROM sys.check_constraints WHERE name = N'CK_Documents_ApplicationResume') AS CheckConstraint,
    (SELECT COUNT(*) FROM sys.indexes WHERE name = N'IX_Documents_Application') AS IndexCreated,
    (SELECT COUNT(*) FROM dbo.Documents WHERE ApplicationId IS NOT NULL) AS ResumesPerRequisition;   -- expect 1, 1, 1, 1, 0
GO
SET NOEXEC OFF;
GO
