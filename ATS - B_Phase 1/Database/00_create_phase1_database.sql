/* =====================================================================
   ATS Phase 1 (new design) - create a NEW database: ATS_Phase1_NK
   The existing database (ATS_Local_NK) is not touched.

   Run order (each in SSMS, database dropdown = ATS_Phase1_NK after this script):
     00_create_phase1_database.sql   (this file, run from master)
     01_create_schema.sql
     02_reference_data.sql
     03_sample_data.sql              (development / test only)
     07_sample_50_candidates.sql     (development / test only)
     08_phase1_schema.sql            (interview panel, scorecards, new candidate fields ...)
     09_phase1_sample_data.sql       (development / test only)
   Then point the API at it in appsettings.Development.json:
     "Ats": "Server=localhost\\SQLEXPRESS;Database=ATS_Phase1_NK;Integrated Security=True;TrustServerCertificate=True"
   ===================================================================== */
SET NOCOUNT ON;
IF DB_ID(N'ATS_Phase1_NK') IS NULL
BEGIN
    CREATE DATABASE ATS_Phase1_NK;
    PRINT 'Database ATS_Phase1_NK created.';
END
ELSE
    PRINT 'Database ATS_Phase1_NK already exists. Nothing changed.';
GO
