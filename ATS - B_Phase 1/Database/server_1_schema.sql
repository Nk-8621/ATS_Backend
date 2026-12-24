/* =====================================================================
   ATS Phase 1 on the server - PART 1 of 3: tables, indexes and defaults (no data, no foreign keys yet).
   Run in the database you created: database dropdown = ATS_Phase1_NK.
   Order: server_1_schema.sql  ->  server_2_data.sql (generated on your PC, "Data only")  ->  server_3_constraints.sql
   Creates objects only inside ATS_Phase1_NK; nothing else on the server is touched.
   ===================================================================== */
SET NOCOUNT ON;
GO
IF DB_NAME() <> N'ATS_Phase1_NK'
BEGIN
    RAISERROR('Choose ATS_Phase1_NK in the database dropdown first. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END;
GO
/****** Object:  Sequence [dbo].[RequisitionCodeSeq]    Script Date: 12/24/2026 12:13:24 PM ******/
CREATE SEQUENCE [dbo].[RequisitionCodeSeq] 
 AS [int]
 START WITH 111
 INCREMENT BY 1
 MINVALUE -2147483648
 MAXVALUE 2147483647
 CACHE 
GO
/****** Object:  Table [dbo].[ApplicationRemarks]    Script Date: 12/24/2026 12:13:24 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[ApplicationRemarks](
	[RemarkId] [int] IDENTITY(1,1) NOT NULL,
	[ApplicationId] [int] NOT NULL,
	[RemarkText] [nvarchar](1000) NOT NULL,
	[CreatedBy] [int] NOT NULL,
	[CreatedOn] [datetime2](0) NOT NULL,
 CONSTRAINT [PK_ApplicationRemarks] PRIMARY KEY CLUSTERED 
(
	[RemarkId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[AtsScoreRequests]    Script Date: 12/24/2026 12:13:24 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[AtsScoreRequests](
	[RequestId] [int] IDENTITY(1,1) NOT NULL,
	[ApplicationId] [int] NOT NULL,
	[ResumeDocumentId] [int] NOT NULL,
	[JdUpdatedOn] [datetime2](0) NOT NULL,
	[Status] [varchar](12) NOT NULL,
	[Score] [decimal](5, 2) NULL,
	[MatchedSkills] [nvarchar](2000) NULL,
	[FailReason] [nvarchar](500) NULL,
	[ClaimToken] [uniqueidentifier] NULL,
	[RequestedBy] [int] NOT NULL,
	[RequestedOn] [datetime2](0) NOT NULL,
	[PickedOn] [datetime2](0) NULL,
	[CompletedOn] [datetime2](0) NULL,
 CONSTRAINT [PK_AtsScoreRequests] PRIMARY KEY CLUSTERED 
(
	[RequestId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[AuditLog]    Script Date: 12/24/2026 12:13:24 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[AuditLog](
	[AuditId] [bigint] IDENTITY(1,1) NOT NULL,
	[EntityName] [varchar](50) NOT NULL,
	[EntityId] [int] NOT NULL,
	[Action] [varchar](10) NOT NULL,
	[Summary] [nvarchar](1000) NULL,
	[ChangedBy] [int] NOT NULL,
	[ChangedOn] [datetime2](0) NOT NULL,
 CONSTRAINT [PK_AuditLog] PRIMARY KEY CLUSTERED 
(
	[AuditId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[CallStatuses]    Script Date: 12/24/2026 12:13:24 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[CallStatuses](
	[CallStatusId] [tinyint] NOT NULL,
	[Name] [nvarchar](30) NOT NULL,
	[CountsAsCalled] [bit] NOT NULL,
	[CountsAsConnected] [bit] NOT NULL,
	[SortOrder] [tinyint] NOT NULL,
 CONSTRAINT [PK_CallStatuses] PRIMARY KEY CLUSTERED 
(
	[CallStatusId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [UQ_CallStatuses_Name] UNIQUE NONCLUSTERED 
(
	[Name] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[CandidateApplications]    Script Date: 12/24/2026 12:13:24 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[CandidateApplications](
	[ApplicationId] [int] IDENTITY(1,1) NOT NULL,
	[CandidateId] [int] NOT NULL,
	[RequisitionId] [int] NOT NULL,
	[CallStatusId] [tinyint] NOT NULL,
	[CallDate] [date] NULL,
	[ScreeningStatusId] [tinyint] NOT NULL,
	[StageId] [tinyint] NULL,
	[IsActive] [bit] NOT NULL,
	[CreatedBy] [int] NOT NULL,
	[CreatedOn] [datetime2](0) NOT NULL,
	[ModifiedBy] [int] NULL,
	[ModifiedOn] [datetime2](0) NULL,
	[CallbackAt] [datetime2](0) NULL,
	[KekaPushedOn] [datetime2](0) NULL,
	[KekaPushedBy] [int] NULL,
	[SubmittedToClient] [nvarchar](150) NULL,
	[SubmittedToClientOn] [date] NULL,
 CONSTRAINT [PK_CandidateApplications] PRIMARY KEY CLUSTERED 
(
	[ApplicationId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [UQ_Applications_CandidateRequisition] UNIQUE NONCLUSTERED 
(
	[CandidateId] ASC,
	[RequisitionId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[Candidates]    Script Date: 12/24/2026 12:13:24 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Candidates](
	[CandidateId] [int] IDENTITY(1,1) NOT NULL,
	[FullName] [nvarchar](100) NOT NULL,
	[Mobile] [char](10) NOT NULL,
	[Email] [nvarchar](254) NOT NULL,
	[ExperienceYrs] [decimal](4, 1) NOT NULL,
	[Location] [nvarchar](100) NULL,
	[Qualification] [nvarchar](100) NULL,
	[CtcLpa] [decimal](6, 2) NULL,
	[SourceId] [tinyint] NOT NULL,
	[CreatedBy] [int] NOT NULL,
	[CreatedOn] [datetime2](0) NOT NULL,
	[ModifiedBy] [int] NULL,
	[ModifiedOn] [datetime2](0) NULL,
	[CurrentCompany] [nvarchar](150) NULL,
	[ExpectedCtcLpa] [decimal](6, 2) NULL,
	[NoticePeriod] [nvarchar](30) NULL,
	[RelevantExperienceYrs] [decimal](4, 1) NULL,
	[PrimarySkills] [nvarchar](300) NULL,
	[SecondarySkills] [nvarchar](300) NULL,
	[PreferredLocation] [nvarchar](100) NULL,
	[AlternateMobile] [char](10) NULL,
	[YearOfPassing] [smallint] NULL,
	[LastWorkingDay] [date] NULL,
 CONSTRAINT [PK_Candidates] PRIMARY KEY CLUSTERED 
(
	[CandidateId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [UQ_Candidates_Email] UNIQUE NONCLUSTERED 
(
	[Email] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [UQ_Candidates_Mobile] UNIQUE NONCLUSTERED 
(
	[Mobile] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[CandidateSources]    Script Date: 12/24/2026 12:13:24 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[CandidateSources](
	[SourceId] [tinyint] NOT NULL,
	[Name] [nvarchar](30) NOT NULL,
	[SortOrder] [tinyint] NOT NULL,
 CONSTRAINT [PK_CandidateSources] PRIMARY KEY CLUSTERED 
(
	[SourceId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [UQ_CandidateSources_Name] UNIQUE NONCLUSTERED 
(
	[Name] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[Documents]    Script Date: 12/24/2026 12:13:24 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Documents](
	[DocumentId] [int] IDENTITY(1,1) NOT NULL,
	[OwnerType] [varchar](20) NOT NULL,
	[OwnerId] [int] NOT NULL,
	[DocType] [varchar](10) NOT NULL,
	[OriginalFileName] [nvarchar](255) NOT NULL,
	[StoredFileName] [nvarchar](100) NOT NULL,
	[ContentType] [varchar](100) NOT NULL,
	[SizeBytes] [int] NOT NULL,
	[IsDeleted] [bit] NOT NULL,
	[UploadedBy] [int] NOT NULL,
	[UploadedOn] [datetime2](0) NOT NULL,
 CONSTRAINT [PK_Documents] PRIMARY KEY CLUSTERED 
(
	[DocumentId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [UQ_Documents_StoredFileName] UNIQUE NONCLUSTERED 
(
	[StoredFileName] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[EvaluationCriteria]    Script Date: 12/24/2026 12:13:24 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[EvaluationCriteria](
	[CriterionId] [smallint] IDENTITY(1,1) NOT NULL,
	[RoundType] [varchar](12) NOT NULL,
	[Name] [nvarchar](100) NOT NULL,
	[Hint] [nvarchar](200) NULL,
	[IsRoleSpecific] [bit] NOT NULL,
	[SortOrder] [tinyint] NOT NULL,
 CONSTRAINT [PK_EvaluationCriteria] PRIMARY KEY CLUSTERED 
(
	[CriterionId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [UQ_Criteria_RoundName] UNIQUE NONCLUSTERED 
(
	[RoundType] ASC,
	[Name] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[Interviewers]    Script Date: 12/24/2026 12:13:24 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Interviewers](
	[InterviewerId] [int] IDENTITY(1,1) NOT NULL,
	[FullName] [nvarchar](100) NOT NULL,
	[Title] [nvarchar](100) NULL,
	[Department] [nvarchar](100) NULL,
	[Email] [nvarchar](254) NULL,
	[UserId] [int] NULL,
	[IsActive] [bit] NOT NULL,
	[CreatedOn] [datetime2](0) NOT NULL,
 CONSTRAINT [PK_Interviewers] PRIMARY KEY CLUSTERED 
(
	[InterviewerId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [UQ_Interviewers_Email] UNIQUE NONCLUSTERED 
(
	[Email] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[InterviewEvents]    Script Date: 12/24/2026 12:13:24 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[InterviewEvents](
	[EventId] [bigint] IDENTITY(1,1) NOT NULL,
	[InterviewId] [int] NOT NULL,
	[EventType] [varchar](12) NOT NULL,
	[Details] [nvarchar](500) NOT NULL,
	[CreatedBy] [int] NOT NULL,
	[CreatedOn] [datetime2](0) NOT NULL,
 CONSTRAINT [PK_InterviewEvents] PRIMARY KEY CLUSTERED 
(
	[EventId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[InterviewPanelMembers]    Script Date: 12/24/2026 12:13:24 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[InterviewPanelMembers](
	[InterviewId] [int] NOT NULL,
	[InterviewerId] [int] NOT NULL,
	[IsLead] [bit] NOT NULL,
 CONSTRAINT [PK_InterviewPanelMembers] PRIMARY KEY CLUSTERED 
(
	[InterviewId] ASC,
	[InterviewerId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[Interviews]    Script Date: 12/24/2026 12:13:24 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Interviews](
	[InterviewId] [int] IDENTITY(1,1) NOT NULL,
	[ApplicationId] [int] NOT NULL,
	[StageId] [tinyint] NOT NULL,
	[ScheduledAt] [datetime2](0) NOT NULL,
	[Feedback] [nvarchar](2000) NULL,
	[CreatedBy] [int] NOT NULL,
	[CreatedOn] [datetime2](0) NOT NULL,
	[ModifiedBy] [int] NULL,
	[ModifiedOn] [datetime2](0) NULL,
	[RoundType] [varchar](12) NOT NULL,
	[DurationMin] [smallint] NOT NULL,
	[Mode] [varchar](10) NOT NULL,
	[Platform] [nvarchar](40) NULL,
	[MeetingLink] [nvarchar](500) NULL,
	[Location] [nvarchar](200) NULL,
	[ContactPhone] [char](10) NULL,
	[CandidateNote] [nvarchar](1000) NULL,
	[PanelNote] [nvarchar](1000) NULL,
	[Status] [varchar](10) NOT NULL,
	[RescheduleCount] [tinyint] NOT NULL,
	[Outcome] [varchar](20) NULL,
	[CancelReason] [nvarchar](200) NULL,
	[CancelledOn] [datetime2](0) NULL,
	[CancelledBy] [int] NULL,
 CONSTRAINT [PK_Interviews] PRIMARY KEY CLUSTERED 
(
	[InterviewId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[InterviewScorecards]    Script Date: 12/24/2026 12:13:24 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[InterviewScorecards](
	[ScorecardId] [int] IDENTITY(1,1) NOT NULL,
	[InterviewId] [int] NOT NULL,
	[InterviewerId] [int] NOT NULL,
	[OverallRating] [tinyint] NOT NULL,
	[Recommendation] [varchar](20) NOT NULL,
	[Strengths] [nvarchar](1000) NOT NULL,
	[Improvements] [nvarchar](1000) NULL,
	[Comments] [nvarchar](2000) NOT NULL,
	[RecordedBy] [int] NOT NULL,
	[RecordedOn] [datetime2](0) NOT NULL,
	[ModifiedOn] [datetime2](0) NULL,
 CONSTRAINT [PK_InterviewScorecards] PRIMARY KEY CLUSTERED 
(
	[ScorecardId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [UQ_Scorecards_InterviewMember] UNIQUE NONCLUSTERED 
(
	[InterviewId] ASC,
	[InterviewerId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[JobDescriptions]    Script Date: 12/24/2026 12:13:24 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[JobDescriptions](
	[JobDescriptionId] [int] IDENTITY(1,1) NOT NULL,
	[RequisitionId] [int] NOT NULL,
	[ExperienceRequired] [nvarchar](50) NULL,
	[Qualification] [nvarchar](150) NULL,
	[BudgetRange] [nvarchar](50) NULL,
	[NoticePeriod] [nvarchar](50) NULL,
	[KeySkills] [nvarchar](1000) NULL,
	[Responsibilities] [nvarchar](4000) NULL,
	[JdDocumentId] [int] NULL,
	[CreatedBy] [int] NOT NULL,
	[CreatedOn] [datetime2](0) NOT NULL,
	[ModifiedBy] [int] NULL,
	[ModifiedOn] [datetime2](0) NULL,
 CONSTRAINT [PK_JobDescriptions] PRIMARY KEY CLUSTERED 
(
	[JobDescriptionId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [UQ_JobDescriptions_Requisition] UNIQUE NONCLUSTERED 
(
	[RequisitionId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[JobPortals]    Script Date: 12/24/2026 12:13:24 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[JobPortals](
	[PortalId] [tinyint] NOT NULL,
	[Name] [nvarchar](30) NOT NULL,
	[SortOrder] [tinyint] NOT NULL,
 CONSTRAINT [PK_JobPortals] PRIMARY KEY CLUSTERED 
(
	[PortalId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [UQ_JobPortals_Name] UNIQUE NONCLUSTERED 
(
	[Name] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[KpiTargets]    Script Date: 12/24/2026 12:13:24 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[KpiTargets](
	[KpiTargetId] [int] IDENTITY(1,1) NOT NULL,
	[RecruiterUserId] [int] NOT NULL,
	[KpiCode] [varchar](20) NOT NULL,
	[TargetValue] [decimal](7, 2) NOT NULL,
	[ModifiedBy] [int] NULL,
	[ModifiedOn] [datetime2](0) NULL,
 CONSTRAINT [PK_KpiTargets] PRIMARY KEY CLUSTERED 
(
	[KpiTargetId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [UQ_KpiTargets_RecruiterKpi] UNIQUE NONCLUSTERED 
(
	[RecruiterUserId] ASC,
	[KpiCode] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[PipelineStages]    Script Date: 12/24/2026 12:13:24 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[PipelineStages](
	[StageId] [tinyint] NOT NULL,
	[Name] [nvarchar](30) NOT NULL,
	[SortOrder] [tinyint] NOT NULL,
	[IsInterviewRound] [bit] NOT NULL,
	[IsTerminal] [bit] NOT NULL,
 CONSTRAINT [PK_PipelineStages] PRIMARY KEY CLUSTERED 
(
	[StageId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [UQ_PipelineStages_Name] UNIQUE NONCLUSTERED 
(
	[Name] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[RequisitionPostings]    Script Date: 12/24/2026 12:13:24 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[RequisitionPostings](
	[RequisitionId] [int] NOT NULL,
	[PortalId] [tinyint] NOT NULL,
	[IsPosted] [bit] NOT NULL,
	[PostedOn] [date] NULL,
	[ModifiedBy] [int] NULL,
	[ModifiedOn] [datetime2](0) NULL,
 CONSTRAINT [PK_RequisitionPostings] PRIMARY KEY CLUSTERED 
(
	[RequisitionId] ASC,
	[PortalId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[Requisitions]    Script Date: 12/24/2026 12:13:24 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Requisitions](
	[RequisitionId] [int] IDENTITY(1,1) NOT NULL,
	[ReqCode] [varchar](20) NOT NULL,
	[Title] [nvarchar](150) NOT NULL,
	[Location] [nvarchar](100) NOT NULL,
	[Openings] [smallint] NOT NULL,
	[Status] [varchar](10) NOT NULL,
	[RecruiterUserId] [int] NOT NULL,
	[HireType] [varchar](10) NOT NULL,
	[ClientName] [nvarchar](150) NULL,
	[IsDeleted] [bit] NOT NULL,
	[CreatedBy] [int] NOT NULL,
	[CreatedOn] [datetime2](0) NOT NULL,
	[ModifiedBy] [int] NULL,
	[ModifiedOn] [datetime2](0) NULL,
	[StartDate] [date] NOT NULL,
	[EndDate] [date] NULL,
 CONSTRAINT [PK_Requisitions] PRIMARY KEY CLUSTERED 
(
	[RequisitionId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [UQ_Requisitions_ReqCode] UNIQUE NONCLUSTERED 
(
	[ReqCode] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[Roles]    Script Date: 12/24/2026 12:13:24 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Roles](
	[RoleId] [tinyint] NOT NULL,
	[RoleCode] [varchar](30) NOT NULL,
	[RoleName] [nvarchar](50) NOT NULL,
 CONSTRAINT [PK_Roles] PRIMARY KEY CLUSTERED 
(
	[RoleId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [UQ_Roles_RoleCode] UNIQUE NONCLUSTERED 
(
	[RoleCode] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[ScorecardRatings]    Script Date: 12/24/2026 12:13:24 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[ScorecardRatings](
	[ScorecardId] [int] NOT NULL,
	[Criterion] [nvarchar](100) NOT NULL,
	[IsRoleSpecific] [bit] NOT NULL,
	[Rating] [tinyint] NOT NULL,
 CONSTRAINT [PK_ScorecardRatings] PRIMARY KEY CLUSTERED 
(
	[ScorecardId] ASC,
	[Criterion] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[ScreeningStatuses]    Script Date: 12/24/2026 12:13:24 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[ScreeningStatuses](
	[ScreeningStatusId] [tinyint] NOT NULL,
	[Name] [nvarchar](30) NOT NULL,
	[SortOrder] [tinyint] NOT NULL,
 CONSTRAINT [PK_ScreeningStatuses] PRIMARY KEY CLUSTERED 
(
	[ScreeningStatusId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [UQ_ScreeningStatuses_Name] UNIQUE NONCLUSTERED 
(
	[Name] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[StatusHistory]    Script Date: 12/24/2026 12:13:24 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[StatusHistory](
	[HistoryId] [bigint] IDENTITY(1,1) NOT NULL,
	[ApplicationId] [int] NOT NULL,
	[FieldName] [varchar](10) NOT NULL,
	[OldValue] [nvarchar](30) NULL,
	[NewValue] [nvarchar](30) NOT NULL,
	[ActionDate] [date] NOT NULL,
	[ChangedBy] [int] NOT NULL,
	[ChangedOn] [datetime2](0) NOT NULL,
 CONSTRAINT [PK_StatusHistory] PRIMARY KEY CLUSTERED 
(
	[HistoryId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[Users]    Script Date: 12/24/2026 12:13:24 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Users](
	[UserId] [int] IDENTITY(1,1) NOT NULL,
	[Username] [nvarchar](50) NOT NULL,
	[PasswordHash] [nvarchar](256) NOT NULL,
	[FullName] [nvarchar](100) NOT NULL,
	[Email] [nvarchar](254) NULL,
	[RoleId] [tinyint] NOT NULL,
	[IsActive] [bit] NOT NULL,
	[MustChangePassword] [bit] NOT NULL,
	[FailedLoginCount] [int] NOT NULL,
	[LockoutUntil] [datetime2](0) NULL,
	[LastLoginOn] [datetime2](0) NULL,
	[CreatedBy] [int] NULL,
	[CreatedOn] [datetime2](0) NOT NULL,
	[ModifiedBy] [int] NULL,
	[ModifiedOn] [datetime2](0) NULL,
 CONSTRAINT [PK_Users] PRIMARY KEY CLUSTERED 
(
	[UserId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [UQ_Users_Username] UNIQUE NONCLUSTERED 
(
	[Username] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Index [IX_Remarks_Application]    Script Date: 12/24/2026 12:13:24 PM ******/
CREATE NONCLUSTERED INDEX [IX_Remarks_Application] ON [dbo].[ApplicationRemarks]
(
	[ApplicationId] ASC,
	[CreatedOn] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_AtsScore_Application]    Script Date: 12/24/2026 12:13:24 PM ******/
CREATE NONCLUSTERED INDEX [IX_AtsScore_Application] ON [dbo].[AtsScoreRequests]
(
	[ApplicationId] ASC,
	[RequestId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_AtsScore_Queue]    Script Date: 12/24/2026 12:13:24 PM ******/
CREATE NONCLUSTERED INDEX [IX_AtsScore_Queue] ON [dbo].[AtsScoreRequests]
(
	[Status] ASC,
	[RequestedOn] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [UX_AtsScore_OneOpenPerApplication]    Script Date: 12/24/2026 12:13:24 PM ******/
CREATE UNIQUE NONCLUSTERED INDEX [UX_AtsScore_OneOpenPerApplication] ON [dbo].[AtsScoreRequests]
(
	[ApplicationId] ASC
)
WHERE ([Status] IN ('Pending', 'Processing'))
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_AuditLog_Entity]    Script Date: 12/24/2026 12:13:24 PM ******/
CREATE NONCLUSTERED INDEX [IX_AuditLog_Entity] ON [dbo].[AuditLog]
(
	[EntityName] ASC,
	[EntityId] ASC,
	[ChangedOn] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_Applications_Requisition]    Script Date: 12/24/2026 12:13:24 PM ******/
CREATE NONCLUSTERED INDEX [IX_Applications_Requisition] ON [dbo].[CandidateApplications]
(
	[RequisitionId] ASC
)
INCLUDE([CallStatusId],[CallDate],[ScreeningStatusId],[StageId]) 
WHERE ([IsActive]=(1))
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_Documents_Owner]    Script Date: 12/24/2026 12:13:24 PM ******/
CREATE NONCLUSTERED INDEX [IX_Documents_Owner] ON [dbo].[Documents]
(
	[OwnerType] ASC,
	[OwnerId] ASC,
	[DocType] ASC
)
WHERE ([IsDeleted]=(0))
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_Events_Interview]    Script Date: 12/24/2026 12:13:24 PM ******/
CREATE NONCLUSTERED INDEX [IX_Events_Interview] ON [dbo].[InterviewEvents]
(
	[InterviewId] ASC,
	[CreatedOn] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_Panel_Interviewer]    Script Date: 12/24/2026 12:13:24 PM ******/
CREATE NONCLUSTERED INDEX [IX_Panel_Interviewer] ON [dbo].[InterviewPanelMembers]
(
	[InterviewerId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_Interviews_ScheduledAt]    Script Date: 12/24/2026 12:13:24 PM ******/
CREATE NONCLUSTERED INDEX [IX_Interviews_ScheduledAt] ON [dbo].[Interviews]
(
	[ScheduledAt] ASC
)
INCLUDE([ApplicationId],[StageId],[Status]) WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [UX_Interviews_ActiveRound]    Script Date: 12/24/2026 12:13:24 PM ******/
CREATE UNIQUE NONCLUSTERED INDEX [UX_Interviews_ActiveRound] ON [dbo].[Interviews]
(
	[ApplicationId] ASC,
	[StageId] ASC
)
WHERE ([Status] IN ('Scheduled', 'Held', 'Completed'))
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_Requisitions_Recruiter]    Script Date: 12/24/2026 12:13:24 PM ******/
CREATE NONCLUSTERED INDEX [IX_Requisitions_Recruiter] ON [dbo].[Requisitions]
(
	[RecruiterUserId] ASC,
	[IsDeleted] ASC
)
INCLUDE([Status],[Openings]) WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_StatusHistory_Application]    Script Date: 12/24/2026 12:13:24 PM ******/
CREATE NONCLUSTERED INDEX [IX_StatusHistory_Application] ON [dbo].[StatusHistory]
(
	[ApplicationId] ASC,
	[ChangedOn] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_StatusHistory_Daily]    Script Date: 12/24/2026 12:13:24 PM ******/
CREATE NONCLUSTERED INDEX [IX_StatusHistory_Daily] ON [dbo].[StatusHistory]
(
	[ActionDate] ASC,
	[FieldName] ASC
)
INCLUDE([ApplicationId],[NewValue],[ChangedBy]) WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
ALTER TABLE [dbo].[ApplicationRemarks] ADD  CONSTRAINT [DF_Remarks_CreatedOn]  DEFAULT (sysutcdatetime()) FOR [CreatedOn]
GO
ALTER TABLE [dbo].[AtsScoreRequests] ADD  CONSTRAINT [DF_AtsScore_Status]  DEFAULT ('Pending') FOR [Status]
GO
ALTER TABLE [dbo].[AtsScoreRequests] ADD  CONSTRAINT [DF_AtsScore_RequestedOn]  DEFAULT (sysutcdatetime()) FOR [RequestedOn]
GO
ALTER TABLE [dbo].[AuditLog] ADD  CONSTRAINT [DF_AuditLog_ChangedOn]  DEFAULT (sysutcdatetime()) FOR [ChangedOn]
GO
ALTER TABLE [dbo].[CandidateApplications] ADD  CONSTRAINT [DF_Applications_Call]  DEFAULT ((1)) FOR [CallStatusId]
GO
ALTER TABLE [dbo].[CandidateApplications] ADD  CONSTRAINT [DF_Applications_Screening]  DEFAULT ((1)) FOR [ScreeningStatusId]
GO
ALTER TABLE [dbo].[CandidateApplications] ADD  CONSTRAINT [DF_Applications_IsActive]  DEFAULT ((1)) FOR [IsActive]
GO
ALTER TABLE [dbo].[CandidateApplications] ADD  CONSTRAINT [DF_Applications_CreatedOn]  DEFAULT (sysutcdatetime()) FOR [CreatedOn]
GO
ALTER TABLE [dbo].[Candidates] ADD  CONSTRAINT [DF_Candidates_CreatedOn]  DEFAULT (sysutcdatetime()) FOR [CreatedOn]
GO
ALTER TABLE [dbo].[Documents] ADD  CONSTRAINT [DF_Documents_IsDeleted]  DEFAULT ((0)) FOR [IsDeleted]
GO
ALTER TABLE [dbo].[Documents] ADD  CONSTRAINT [DF_Documents_UploadedOn]  DEFAULT (sysutcdatetime()) FOR [UploadedOn]
GO
ALTER TABLE [dbo].[EvaluationCriteria] ADD  CONSTRAINT [DF_Criteria_RoleSpecific]  DEFAULT ((0)) FOR [IsRoleSpecific]
GO
ALTER TABLE [dbo].[Interviewers] ADD  CONSTRAINT [DF_Interviewers_IsActive]  DEFAULT ((1)) FOR [IsActive]
GO
ALTER TABLE [dbo].[Interviewers] ADD  CONSTRAINT [DF_Interviewers_CreatedOn]  DEFAULT (sysutcdatetime()) FOR [CreatedOn]
GO
ALTER TABLE [dbo].[InterviewEvents] ADD  CONSTRAINT [DF_Events_CreatedOn]  DEFAULT (sysutcdatetime()) FOR [CreatedOn]
GO
ALTER TABLE [dbo].[InterviewPanelMembers] ADD  CONSTRAINT [DF_Panel_IsLead]  DEFAULT ((0)) FOR [IsLead]
GO
ALTER TABLE [dbo].[Interviews] ADD  CONSTRAINT [DF_Interviews_CreatedOn]  DEFAULT (sysutcdatetime()) FOR [CreatedOn]
GO
ALTER TABLE [dbo].[Interviews] ADD  CONSTRAINT [DF_Interviews_RoundType]  DEFAULT ('Technical') FOR [RoundType]
GO
ALTER TABLE [dbo].[Interviews] ADD  CONSTRAINT [DF_Interviews_Duration]  DEFAULT ((45)) FOR [DurationMin]
GO
ALTER TABLE [dbo].[Interviews] ADD  CONSTRAINT [DF_Interviews_Mode]  DEFAULT ('Online') FOR [Mode]
GO
ALTER TABLE [dbo].[Interviews] ADD  CONSTRAINT [DF_Interviews_Status]  DEFAULT ('Scheduled') FOR [Status]
GO
ALTER TABLE [dbo].[Interviews] ADD  CONSTRAINT [DF_Interviews_Resched]  DEFAULT ((0)) FOR [RescheduleCount]
GO
ALTER TABLE [dbo].[InterviewScorecards] ADD  CONSTRAINT [DF_Scorecards_RecordedOn]  DEFAULT (sysutcdatetime()) FOR [RecordedOn]
GO
ALTER TABLE [dbo].[JobDescriptions] ADD  CONSTRAINT [DF_JobDescriptions_CreatedOn]  DEFAULT (sysutcdatetime()) FOR [CreatedOn]
GO
ALTER TABLE [dbo].[RequisitionPostings] ADD  CONSTRAINT [DF_RequisitionPostings_IsPosted]  DEFAULT ((0)) FOR [IsPosted]
GO
ALTER TABLE [dbo].[Requisitions] ADD  CONSTRAINT [DF_Requisitions_ReqCode]  DEFAULT ('REQ-'+CONVERT([varchar](10),NEXT VALUE FOR [dbo].[RequisitionCodeSeq])) FOR [ReqCode]
GO
ALTER TABLE [dbo].[Requisitions] ADD  CONSTRAINT [DF_Requisitions_Status]  DEFAULT ('Open') FOR [Status]
GO
ALTER TABLE [dbo].[Requisitions] ADD  CONSTRAINT [DF_Requisitions_HireType]  DEFAULT ('Internal') FOR [HireType]
GO
ALTER TABLE [dbo].[Requisitions] ADD  CONSTRAINT [DF_Requisitions_IsDeleted]  DEFAULT ((0)) FOR [IsDeleted]
GO
ALTER TABLE [dbo].[Requisitions] ADD  CONSTRAINT [DF_Requisitions_CreatedOn]  DEFAULT (sysutcdatetime()) FOR [CreatedOn]
GO
ALTER TABLE [dbo].[Requisitions] ADD  CONSTRAINT [DF_Requisitions_StartDate]  DEFAULT (CONVERT([date],switchoffset(sysdatetimeoffset(),'+05:30'))) FOR [StartDate]
GO
ALTER TABLE [dbo].[ScorecardRatings] ADD  CONSTRAINT [DF_Ratings_RoleSpecific]  DEFAULT ((0)) FOR [IsRoleSpecific]
GO
ALTER TABLE [dbo].[StatusHistory] ADD  CONSTRAINT [DF_StatusHistory_ActionDate]  DEFAULT (CONVERT([date],getdate())) FOR [ActionDate]
GO
ALTER TABLE [dbo].[StatusHistory] ADD  CONSTRAINT [DF_StatusHistory_ChangedOn]  DEFAULT (sysutcdatetime()) FOR [ChangedOn]
GO
ALTER TABLE [dbo].[Users] ADD  CONSTRAINT [DF_Users_IsActive]  DEFAULT ((1)) FOR [IsActive]
GO
ALTER TABLE [dbo].[Users] ADD  CONSTRAINT [DF_Users_MustChange]  DEFAULT ((1)) FOR [MustChangePassword]
GO
ALTER TABLE [dbo].[Users] ADD  CONSTRAINT [DF_Users_Failed]  DEFAULT ((0)) FOR [FailedLoginCount]
GO
ALTER TABLE [dbo].[Users] ADD  CONSTRAINT [DF_Users_CreatedOn]  DEFAULT (sysutcdatetime()) FOR [CreatedOn]
GO
GO
SET NOEXEC OFF;
GO
