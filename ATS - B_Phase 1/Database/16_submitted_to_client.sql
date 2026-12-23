/* =====================================================================
   ATS Phase 1 - client a candidate is submitted to (ATS_Phase1_NK only)
   Run after 15. Safe to run more than once.
   Agreed 23 Dec: when a recruiter moves a candidate to Client Submitted, they enter the client the
   profile is sent to (prefilled from the requisition's client, can be changed per candidate).
   Adds one nullable column; no existing data is changed.
     dbo.CandidateApplications.SubmittedToClient  NVARCHAR(150) NULL
   ===================================================================== */
SET NOCOUNT ON;
GO
IF DB_NAME() <> N'ATS_Phase1_NK'
BEGIN
    RAISERROR('Run this script in the ATS_Phase1_NK database. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END;
GO

IF COL_LENGTH('dbo.CandidateApplications', 'SubmittedToClient') IS NULL
    ALTER TABLE dbo.CandidateApplications ADD SubmittedToClient NVARCHAR(150) NULL;
GO

-- Check: the column exists.
SELECT COLUMN_NAME, DATA_TYPE, CHARACTER_MAXIMUM_LENGTH, IS_NULLABLE
FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'CandidateApplications' AND COLUMN_NAME = 'SubmittedToClient';
GO
SET NOEXEC OFF;
GO
