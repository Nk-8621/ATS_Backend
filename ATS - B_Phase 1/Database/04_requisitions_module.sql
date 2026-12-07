/* =====================================================================
   ATS Phase 1 - Requisitions module: tables and seed
   Tables used by the Requisitions page:
     Roles, Users             - who creates / owns a requisition
     RequisitionCodeSeq       - generates REQ-101, REQ-102, ...
     Requisitions             - the requisition itself
     AuditLog                 - who created / changed it
   Safe to run on its own OR after 01_create_schema.sql: every object is
   created only if it does not exist, and data is inserted only if missing.
   Job posting (RequisitionPostings) and profiles are NOT part of this page yet.
   ===================================================================== */
SET NOCOUNT ON;
GO
/* Runs in the CURRENT database. In SSMS, select your ATS database (e.g. ATS_Local_NK)
   in the database dropdown first, or use: sqlcmd -d ATS_Local_NK ... */
IF DB_NAME() IN (N'master', N'model', N'msdb', N'tempdb')
BEGIN
    RAISERROR('Select your ATS database (e.g. ATS_Local_NK) before running this script. Nothing was changed.', 16, 1);
    SET NOEXEC ON;  -- skip the rest of the script
END;
GO
/* ---------- Roles ---------- */
IF OBJECT_ID(N'dbo.Roles', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Roles (
        RoleId    TINYINT      NOT NULL CONSTRAINT PK_Roles PRIMARY KEY,
        RoleCode  VARCHAR(30)  NOT NULL CONSTRAINT UQ_Roles_RoleCode UNIQUE,
        RoleName  NVARCHAR(50) NOT NULL
    );
END;
GO

/* ---------- Users ---------- */
IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Users (
        UserId              INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
        Username            NVARCHAR(50)   NOT NULL CONSTRAINT UQ_Users_Username UNIQUE,
        PasswordHash        NVARCHAR(256)  NOT NULL,
        FullName            NVARCHAR(100)  NOT NULL,
        Email               NVARCHAR(254)  NULL,
        RoleId              TINYINT        NOT NULL CONSTRAINT FK_Users_Roles REFERENCES dbo.Roles(RoleId),
        IsActive            BIT            NOT NULL CONSTRAINT DF_Users_IsActive DEFAULT (1),
        MustChangePassword  BIT            NOT NULL CONSTRAINT DF_Users_MustChange DEFAULT (1),
        FailedLoginCount    INT            NOT NULL CONSTRAINT DF_Users_Failed DEFAULT (0),
        LockoutUntil        DATETIME2(0)   NULL,
        LastLoginOn         DATETIME2(0)   NULL,
        CreatedBy           INT            NULL CONSTRAINT FK_Users_CreatedBy REFERENCES dbo.Users(UserId),
        CreatedOn           DATETIME2(0)   NOT NULL CONSTRAINT DF_Users_CreatedOn DEFAULT (SYSUTCDATETIME()),
        ModifiedBy          INT            NULL CONSTRAINT FK_Users_ModifiedBy REFERENCES dbo.Users(UserId),
        ModifiedOn          DATETIME2(0)   NULL
    );
END;
GO

/* ---------- Requisition code sequence: REQ-101, REQ-102, ... ---------- */
IF OBJECT_ID(N'dbo.RequisitionCodeSeq', N'SO') IS NULL
    CREATE SEQUENCE dbo.RequisitionCodeSeq AS INT START WITH 101 INCREMENT BY 1;
GO

/* ---------- Requisitions ---------- */
IF OBJECT_ID(N'dbo.Requisitions', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Requisitions (
        RequisitionId    INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Requisitions PRIMARY KEY,
        ReqCode          VARCHAR(20)    NOT NULL
                         CONSTRAINT DF_Requisitions_ReqCode DEFAULT ('REQ-' + CAST(NEXT VALUE FOR dbo.RequisitionCodeSeq AS VARCHAR(10)))
                         CONSTRAINT UQ_Requisitions_ReqCode UNIQUE,
        Title            NVARCHAR(150)  NOT NULL,
        Location         NVARCHAR(100)  NOT NULL,
        Openings         SMALLINT       NOT NULL CONSTRAINT CK_Requisitions_Openings CHECK (Openings >= 1),
        Status           VARCHAR(10)    NOT NULL CONSTRAINT DF_Requisitions_Status DEFAULT ('Open')
                         CONSTRAINT CK_Requisitions_Status CHECK (Status IN ('Open', 'On hold', 'Closed')),
        RecruiterUserId  INT            NOT NULL CONSTRAINT FK_Requisitions_Recruiter REFERENCES dbo.Users(UserId),
        HireType         VARCHAR(10)    NOT NULL CONSTRAINT DF_Requisitions_HireType DEFAULT ('Internal')
                         CONSTRAINT CK_Requisitions_HireType CHECK (HireType IN ('Internal', 'Client')),
        ClientName       NVARCHAR(150)  NULL,
        IsDeleted        BIT            NOT NULL CONSTRAINT DF_Requisitions_IsDeleted DEFAULT (0),
        CreatedBy        INT            NOT NULL CONSTRAINT FK_Requisitions_CreatedBy REFERENCES dbo.Users(UserId),
        CreatedOn        DATETIME2(0)   NOT NULL CONSTRAINT DF_Requisitions_CreatedOn DEFAULT (SYSUTCDATETIME()),
        ModifiedBy       INT            NULL CONSTRAINT FK_Requisitions_ModifiedBy REFERENCES dbo.Users(UserId),
        ModifiedOn       DATETIME2(0)   NULL,
        StartDate        DATE           NOT NULL CONSTRAINT DF_Requisitions_StartDate DEFAULT (CAST(SWITCHOFFSET(SYSDATETIMEOFFSET(), '+05:30') AS DATE)),
        EndDate          DATE           NULL,
        CONSTRAINT CK_Requisitions_ClientName CHECK (HireType = 'Client' OR ClientName IS NULL),
        CONSTRAINT CK_Requisitions_EndDate CHECK ((Status = 'Closed' AND EndDate IS NOT NULL AND EndDate >= StartDate)
                                               OR (Status <> 'Closed' AND EndDate IS NULL))
    );
    CREATE INDEX IX_Requisitions_Recruiter ON dbo.Requisitions (RecruiterUserId, IsDeleted) INCLUDE (Status, Openings);
END;
GO

/* ---------- AuditLog ---------- */
IF OBJECT_ID(N'dbo.AuditLog', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AuditLog (
        AuditId     BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_AuditLog PRIMARY KEY,
        EntityName  VARCHAR(50)    NOT NULL,
        EntityId    INT            NOT NULL,
        Action      VARCHAR(10)    NOT NULL CONSTRAINT CK_AuditLog_Action CHECK (Action IN ('Create', 'Update', 'Delete')),
        Summary     NVARCHAR(1000) NULL,
        ChangedBy   INT            NOT NULL CONSTRAINT FK_AuditLog_ChangedBy REFERENCES dbo.Users(UserId),
        ChangedOn   DATETIME2(0)   NOT NULL CONSTRAINT DF_AuditLog_ChangedOn DEFAULT (SYSUTCDATETIME())
    );
    CREATE INDEX IX_AuditLog_Entity ON dbo.AuditLog (EntityName, EntityId, ChangedOn);
END;
GO

/* ---------- Seed: roles (all environments) ---------- */
IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE RoleId = 1)
    INSERT INTO dbo.Roles (RoleId, RoleCode, RoleName) VALUES (1, 'RECRUITER', N'Recruiter');
IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE RoleId = 2)
    INSERT INTO dbo.Roles (RoleId, RoleCode, RoleName) VALUES (2, 'HR_MANAGER', N'HR Manager');
GO

/* ---------- Seed: sample users (dev/test only; only when Users is empty) ----------
   Password hashes are placeholders - set real passwords through the application. */
IF NOT EXISTS (SELECT 1 FROM dbo.Users)
BEGIN
    SET IDENTITY_INSERT dbo.Users ON;
    INSERT INTO dbo.Users (UserId, Username, PasswordHash, FullName, Email, RoleId) VALUES
        (1, N'hrmanager', N'SEED-PLACEHOLDER-SET-VIA-APP', N'HR Manager', N'hr.manager@example.com', 2),
        (2, N'anil',      N'SEED-PLACEHOLDER-SET-VIA-APP', N'Anil',       N'anil@example.com',       1),
        (3, N'priya',     N'SEED-PLACEHOLDER-SET-VIA-APP', N'Priya',      N'priya@example.com',      1),
        (4, N'kiran',     N'SEED-PLACEHOLDER-SET-VIA-APP', N'Kiran',      N'kiran@example.com',      1);
    SET IDENTITY_INSERT dbo.Users OFF;
END;
GO

/* ---------- How a requisition is created (what the API runs) ----------
   ReqCode, Status ('Open'), HireType ('Internal'), IsDeleted (0), CreatedOn and
   StartDate (today, India date) come from column defaults. EndDate is set when Closed.

   INSERT INTO dbo.Requisitions (Title, Location, Openings, RecruiterUserId, CreatedBy)
   OUTPUT INSERTED.RequisitionId, INSERTED.ReqCode
   VALUES (N'SAP ABAP Developer', N'Hyderabad', 2, 2, 2);
*/

SELECT ReqCode, Title, Location, Openings, Status, RecruiterUserId, StartDate, EndDate FROM dbo.Requisitions WHERE IsDeleted = 0 ORDER BY RequisitionId;
GO

SET NOEXEC OFF;  -- re-enable execution for this session
GO
