/* =====================================================================
   ATS Phase 1 - more candidate fields for Add candidate (ATS_Phase1_NK only)
   Run after 08 (and after 10 if you use the demo data). Safe to run more than once.
   Adds optional columns to dbo.Candidates; nothing existing is changed or removed:
     RelevantExperienceYrs  years in the skill the requisition needs (0-60, not above total experience)
     PrimarySkills          main skills, comma separated
     SecondarySkills        other skills, comma separated
     PreferredLocation      where the candidate wants to work
     AlternateMobile        second 10-digit mobile (6-9...), different from Mobile
     YearOfPassing          year of the highest qualification (1970-2100)
   ===================================================================== */
SET NOCOUNT ON;
GO
IF DB_NAME() <> N'ATS_Phase1_NK'
BEGIN
    RAISERROR('Run this script in the ATS_Phase1_NK database. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END;
GO

IF COL_LENGTH('dbo.Candidates', 'RelevantExperienceYrs') IS NULL
    ALTER TABLE dbo.Candidates ADD
        RelevantExperienceYrs DECIMAL(4,1)  NULL CONSTRAINT CK_Candidates_RelevantExp CHECK (RelevantExperienceYrs BETWEEN 0 AND 60),
        PrimarySkills         NVARCHAR(300) NULL,
        SecondarySkills       NVARCHAR(300) NULL,
        PreferredLocation     NVARCHAR(100) NULL,
        AlternateMobile       CHAR(10)      NULL CONSTRAINT CK_Candidates_AltMobile
                              CHECK (AlternateMobile LIKE '[6-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9]'),
        YearOfPassing         SMALLINT      NULL CONSTRAINT CK_Candidates_YearOfPassing CHECK (YearOfPassing BETWEEN 1970 AND 2100);
GO

-- Relevant experience cannot be more than total experience (added separately: it needs the new column to exist).
IF OBJECT_ID('dbo.CK_Candidates_RelevantLeTotal', 'C') IS NULL
    ALTER TABLE dbo.Candidates ADD CONSTRAINT CK_Candidates_RelevantLeTotal
        CHECK (RelevantExperienceYrs IS NULL OR RelevantExperienceYrs <= ExperienceYrs);
GO
SET NOEXEC OFF;
GO
