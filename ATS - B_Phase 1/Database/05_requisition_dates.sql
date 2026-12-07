/* =====================================================================
   ATS Phase 1 - Add Start date / End date to Requisitions (7 Dec 2026)
   For a database created BEFORE this change. Safe to run more than once.
   (New databases already get these columns from 01 / 04.)
     StartDate - the day the requisition was created (India date)
     EndDate   - the day it was Closed; empty while Open / On hold
   Existing rows: StartDate = created date; Closed rows get EndDate = last modified date.
   ===================================================================== */
SET NOCOUNT ON;
GO
/* Runs in the CURRENT database. In SSMS, select your ATS database (e.g. ATS_Local_NK) first. */
IF DB_NAME() IN (N'master', N'model', N'msdb', N'tempdb')
BEGIN
    RAISERROR('Select your ATS database (e.g. ATS_Local_NK) before running this script. Nothing was changed.', 16, 1);
    SET NOEXEC ON;  -- skip the rest of the script
END;
GO

IF COL_LENGTH(N'dbo.Requisitions', N'StartDate') IS NULL
    ALTER TABLE dbo.Requisitions ADD StartDate DATE NULL;
IF COL_LENGTH(N'dbo.Requisitions', N'EndDate') IS NULL
    ALTER TABLE dbo.Requisitions ADD EndDate DATE NULL;
GO

/* Fill the dates for existing rows (created date in India time). */
UPDATE dbo.Requisitions
SET StartDate = CAST(SWITCHOFFSET(TODATETIMEOFFSET(CreatedOn, '+00:00'), '+05:30') AS DATE)
WHERE StartDate IS NULL;

UPDATE dbo.Requisitions
SET EndDate = CAST(SWITCHOFFSET(TODATETIMEOFFSET(COALESCE(ModifiedOn, CreatedOn), '+00:00'), '+05:30') AS DATE)
WHERE Status = 'Closed' AND EndDate IS NULL;

UPDATE dbo.Requisitions SET EndDate = NULL WHERE Status <> 'Closed' AND EndDate IS NOT NULL;
UPDATE dbo.Requisitions SET EndDate = StartDate WHERE EndDate < StartDate;
GO

/* StartDate is always filled from now on. */
IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Requisitions') AND name = N'StartDate' AND is_nullable = 1)
    ALTER TABLE dbo.Requisitions ALTER COLUMN StartDate DATE NOT NULL;
GO

IF OBJECT_ID(N'dbo.DF_Requisitions_StartDate', N'D') IS NULL
    ALTER TABLE dbo.Requisitions ADD CONSTRAINT DF_Requisitions_StartDate
        DEFAULT (CAST(SWITCHOFFSET(SYSDATETIMEOFFSET(), '+05:30') AS DATE)) FOR StartDate;

IF OBJECT_ID(N'dbo.CK_Requisitions_EndDate', N'C') IS NULL
    ALTER TABLE dbo.Requisitions ADD CONSTRAINT CK_Requisitions_EndDate
        CHECK ((Status = 'Closed' AND EndDate IS NOT NULL AND EndDate >= StartDate)
            OR (Status <> 'Closed' AND EndDate IS NULL));
GO

SELECT ReqCode, Title, Status, StartDate, EndDate FROM dbo.Requisitions WHERE IsDeleted = 0 ORDER BY RequisitionId;
GO

SET NOEXEC OFF;  -- re-enable execution for this session
GO
