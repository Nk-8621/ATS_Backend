/* =====================================================================
   ATS Phase 1 on the server - PART 3 of 3: foreign keys and check rules, then the requisition-code counter.
   Run after the data (part 2). Database dropdown = ATS_Phase1_NK.
   ===================================================================== */
SET NOCOUNT ON;
GO
IF DB_NAME() <> N'ATS_Phase1_NK'
BEGIN
    RAISERROR('Choose ATS_Phase1_NK in the database dropdown first. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END;
GO
ALTER TABLE [dbo].[ApplicationRemarks]  WITH CHECK ADD  CONSTRAINT [FK_Remarks_Application] FOREIGN KEY([ApplicationId])
REFERENCES [dbo].[CandidateApplications] ([ApplicationId])
GO
ALTER TABLE [dbo].[ApplicationRemarks] CHECK CONSTRAINT [FK_Remarks_Application]
GO
ALTER TABLE [dbo].[ApplicationRemarks]  WITH CHECK ADD  CONSTRAINT [FK_Remarks_CreatedBy] FOREIGN KEY([CreatedBy])
REFERENCES [dbo].[Users] ([UserId])
GO
ALTER TABLE [dbo].[ApplicationRemarks] CHECK CONSTRAINT [FK_Remarks_CreatedBy]
GO
ALTER TABLE [dbo].[AtsScoreRequests]  WITH CHECK ADD  CONSTRAINT [FK_AtsScore_Application] FOREIGN KEY([ApplicationId])
REFERENCES [dbo].[CandidateApplications] ([ApplicationId])
GO
ALTER TABLE [dbo].[AtsScoreRequests] CHECK CONSTRAINT [FK_AtsScore_Application]
GO
ALTER TABLE [dbo].[AtsScoreRequests]  WITH CHECK ADD  CONSTRAINT [FK_AtsScore_RequestedBy] FOREIGN KEY([RequestedBy])
REFERENCES [dbo].[Users] ([UserId])
GO
ALTER TABLE [dbo].[AtsScoreRequests] CHECK CONSTRAINT [FK_AtsScore_RequestedBy]
GO
ALTER TABLE [dbo].[AtsScoreRequests]  WITH CHECK ADD  CONSTRAINT [FK_AtsScore_Resume] FOREIGN KEY([ResumeDocumentId])
REFERENCES [dbo].[Documents] ([DocumentId])
GO
ALTER TABLE [dbo].[AtsScoreRequests] CHECK CONSTRAINT [FK_AtsScore_Resume]
GO
ALTER TABLE [dbo].[AuditLog]  WITH CHECK ADD  CONSTRAINT [FK_AuditLog_ChangedBy] FOREIGN KEY([ChangedBy])
REFERENCES [dbo].[Users] ([UserId])
GO
ALTER TABLE [dbo].[AuditLog] CHECK CONSTRAINT [FK_AuditLog_ChangedBy]
GO
ALTER TABLE [dbo].[CandidateApplications]  WITH CHECK ADD  CONSTRAINT [FK_Applications_CallStatus] FOREIGN KEY([CallStatusId])
REFERENCES [dbo].[CallStatuses] ([CallStatusId])
GO
ALTER TABLE [dbo].[CandidateApplications] CHECK CONSTRAINT [FK_Applications_CallStatus]
GO
ALTER TABLE [dbo].[CandidateApplications]  WITH CHECK ADD  CONSTRAINT [FK_Applications_Candidate] FOREIGN KEY([CandidateId])
REFERENCES [dbo].[Candidates] ([CandidateId])
GO
ALTER TABLE [dbo].[CandidateApplications] CHECK CONSTRAINT [FK_Applications_Candidate]
GO
ALTER TABLE [dbo].[CandidateApplications]  WITH CHECK ADD  CONSTRAINT [FK_Applications_CreatedBy] FOREIGN KEY([CreatedBy])
REFERENCES [dbo].[Users] ([UserId])
GO
ALTER TABLE [dbo].[CandidateApplications] CHECK CONSTRAINT [FK_Applications_CreatedBy]
GO
ALTER TABLE [dbo].[CandidateApplications]  WITH CHECK ADD  CONSTRAINT [FK_Applications_KekaPushedBy] FOREIGN KEY([KekaPushedBy])
REFERENCES [dbo].[Users] ([UserId])
GO
ALTER TABLE [dbo].[CandidateApplications] CHECK CONSTRAINT [FK_Applications_KekaPushedBy]
GO
ALTER TABLE [dbo].[CandidateApplications]  WITH CHECK ADD  CONSTRAINT [FK_Applications_ModifiedBy] FOREIGN KEY([ModifiedBy])
REFERENCES [dbo].[Users] ([UserId])
GO
ALTER TABLE [dbo].[CandidateApplications] CHECK CONSTRAINT [FK_Applications_ModifiedBy]
GO
ALTER TABLE [dbo].[CandidateApplications]  WITH CHECK ADD  CONSTRAINT [FK_Applications_Requisition] FOREIGN KEY([RequisitionId])
REFERENCES [dbo].[Requisitions] ([RequisitionId])
GO
ALTER TABLE [dbo].[CandidateApplications] CHECK CONSTRAINT [FK_Applications_Requisition]
GO
ALTER TABLE [dbo].[CandidateApplications]  WITH CHECK ADD  CONSTRAINT [FK_Applications_Screening] FOREIGN KEY([ScreeningStatusId])
REFERENCES [dbo].[ScreeningStatuses] ([ScreeningStatusId])
GO
ALTER TABLE [dbo].[CandidateApplications] CHECK CONSTRAINT [FK_Applications_Screening]
GO
ALTER TABLE [dbo].[CandidateApplications]  WITH CHECK ADD  CONSTRAINT [FK_Applications_Stage] FOREIGN KEY([StageId])
REFERENCES [dbo].[PipelineStages] ([StageId])
GO
ALTER TABLE [dbo].[CandidateApplications] CHECK CONSTRAINT [FK_Applications_Stage]
GO
ALTER TABLE [dbo].[Candidates]  WITH CHECK ADD  CONSTRAINT [FK_Candidates_CreatedBy] FOREIGN KEY([CreatedBy])
REFERENCES [dbo].[Users] ([UserId])
GO
ALTER TABLE [dbo].[Candidates] CHECK CONSTRAINT [FK_Candidates_CreatedBy]
GO
ALTER TABLE [dbo].[Candidates]  WITH CHECK ADD  CONSTRAINT [FK_Candidates_ModifiedBy] FOREIGN KEY([ModifiedBy])
REFERENCES [dbo].[Users] ([UserId])
GO
ALTER TABLE [dbo].[Candidates] CHECK CONSTRAINT [FK_Candidates_ModifiedBy]
GO
ALTER TABLE [dbo].[Candidates]  WITH CHECK ADD  CONSTRAINT [FK_Candidates_Source] FOREIGN KEY([SourceId])
REFERENCES [dbo].[CandidateSources] ([SourceId])
GO
ALTER TABLE [dbo].[Candidates] CHECK CONSTRAINT [FK_Candidates_Source]
GO
ALTER TABLE [dbo].[Documents]  WITH CHECK ADD  CONSTRAINT [FK_Documents_UploadedBy] FOREIGN KEY([UploadedBy])
REFERENCES [dbo].[Users] ([UserId])
GO
ALTER TABLE [dbo].[Documents] CHECK CONSTRAINT [FK_Documents_UploadedBy]
GO
ALTER TABLE [dbo].[Interviewers]  WITH CHECK ADD  CONSTRAINT [FK_Interviewers_User] FOREIGN KEY([UserId])
REFERENCES [dbo].[Users] ([UserId])
GO
ALTER TABLE [dbo].[Interviewers] CHECK CONSTRAINT [FK_Interviewers_User]
GO
ALTER TABLE [dbo].[InterviewEvents]  WITH CHECK ADD  CONSTRAINT [FK_Events_CreatedBy] FOREIGN KEY([CreatedBy])
REFERENCES [dbo].[Users] ([UserId])
GO
ALTER TABLE [dbo].[InterviewEvents] CHECK CONSTRAINT [FK_Events_CreatedBy]
GO
ALTER TABLE [dbo].[InterviewEvents]  WITH CHECK ADD  CONSTRAINT [FK_Events_Interview] FOREIGN KEY([InterviewId])
REFERENCES [dbo].[Interviews] ([InterviewId])
GO
ALTER TABLE [dbo].[InterviewEvents] CHECK CONSTRAINT [FK_Events_Interview]
GO
ALTER TABLE [dbo].[InterviewPanelMembers]  WITH CHECK ADD  CONSTRAINT [FK_Panel_Interview] FOREIGN KEY([InterviewId])
REFERENCES [dbo].[Interviews] ([InterviewId])
GO
ALTER TABLE [dbo].[InterviewPanelMembers] CHECK CONSTRAINT [FK_Panel_Interview]
GO
ALTER TABLE [dbo].[InterviewPanelMembers]  WITH CHECK ADD  CONSTRAINT [FK_Panel_Interviewer] FOREIGN KEY([InterviewerId])
REFERENCES [dbo].[Interviewers] ([InterviewerId])
GO
ALTER TABLE [dbo].[InterviewPanelMembers] CHECK CONSTRAINT [FK_Panel_Interviewer]
GO
ALTER TABLE [dbo].[Interviews]  WITH CHECK ADD  CONSTRAINT [FK_Interviews_Application] FOREIGN KEY([ApplicationId])
REFERENCES [dbo].[CandidateApplications] ([ApplicationId])
GO
ALTER TABLE [dbo].[Interviews] CHECK CONSTRAINT [FK_Interviews_Application]
GO
ALTER TABLE [dbo].[Interviews]  WITH CHECK ADD  CONSTRAINT [FK_Interviews_CancelledBy] FOREIGN KEY([CancelledBy])
REFERENCES [dbo].[Users] ([UserId])
GO
ALTER TABLE [dbo].[Interviews] CHECK CONSTRAINT [FK_Interviews_CancelledBy]
GO
ALTER TABLE [dbo].[Interviews]  WITH CHECK ADD  CONSTRAINT [FK_Interviews_CreatedBy] FOREIGN KEY([CreatedBy])
REFERENCES [dbo].[Users] ([UserId])
GO
ALTER TABLE [dbo].[Interviews] CHECK CONSTRAINT [FK_Interviews_CreatedBy]
GO
ALTER TABLE [dbo].[Interviews]  WITH CHECK ADD  CONSTRAINT [FK_Interviews_ModifiedBy] FOREIGN KEY([ModifiedBy])
REFERENCES [dbo].[Users] ([UserId])
GO
ALTER TABLE [dbo].[Interviews] CHECK CONSTRAINT [FK_Interviews_ModifiedBy]
GO
ALTER TABLE [dbo].[Interviews]  WITH CHECK ADD  CONSTRAINT [FK_Interviews_Stage] FOREIGN KEY([StageId])
REFERENCES [dbo].[PipelineStages] ([StageId])
GO
ALTER TABLE [dbo].[Interviews] CHECK CONSTRAINT [FK_Interviews_Stage]
GO
ALTER TABLE [dbo].[InterviewScorecards]  WITH CHECK ADD  CONSTRAINT [FK_Scorecards_Interview] FOREIGN KEY([InterviewId])
REFERENCES [dbo].[Interviews] ([InterviewId])
GO
ALTER TABLE [dbo].[InterviewScorecards] CHECK CONSTRAINT [FK_Scorecards_Interview]
GO
ALTER TABLE [dbo].[InterviewScorecards]  WITH CHECK ADD  CONSTRAINT [FK_Scorecards_Interviewer] FOREIGN KEY([InterviewerId])
REFERENCES [dbo].[Interviewers] ([InterviewerId])
GO
ALTER TABLE [dbo].[InterviewScorecards] CHECK CONSTRAINT [FK_Scorecards_Interviewer]
GO
ALTER TABLE [dbo].[InterviewScorecards]  WITH CHECK ADD  CONSTRAINT [FK_Scorecards_RecordedBy] FOREIGN KEY([RecordedBy])
REFERENCES [dbo].[Users] ([UserId])
GO
ALTER TABLE [dbo].[InterviewScorecards] CHECK CONSTRAINT [FK_Scorecards_RecordedBy]
GO
ALTER TABLE [dbo].[JobDescriptions]  WITH CHECK ADD  CONSTRAINT [FK_JobDescriptions_CreatedBy] FOREIGN KEY([CreatedBy])
REFERENCES [dbo].[Users] ([UserId])
GO
ALTER TABLE [dbo].[JobDescriptions] CHECK CONSTRAINT [FK_JobDescriptions_CreatedBy]
GO
ALTER TABLE [dbo].[JobDescriptions]  WITH CHECK ADD  CONSTRAINT [FK_JobDescriptions_Document] FOREIGN KEY([JdDocumentId])
REFERENCES [dbo].[Documents] ([DocumentId])
GO
ALTER TABLE [dbo].[JobDescriptions] CHECK CONSTRAINT [FK_JobDescriptions_Document]
GO
ALTER TABLE [dbo].[JobDescriptions]  WITH CHECK ADD  CONSTRAINT [FK_JobDescriptions_ModifiedBy] FOREIGN KEY([ModifiedBy])
REFERENCES [dbo].[Users] ([UserId])
GO
ALTER TABLE [dbo].[JobDescriptions] CHECK CONSTRAINT [FK_JobDescriptions_ModifiedBy]
GO
ALTER TABLE [dbo].[JobDescriptions]  WITH CHECK ADD  CONSTRAINT [FK_JobDescriptions_Requisition] FOREIGN KEY([RequisitionId])
REFERENCES [dbo].[Requisitions] ([RequisitionId])
GO
ALTER TABLE [dbo].[JobDescriptions] CHECK CONSTRAINT [FK_JobDescriptions_Requisition]
GO
ALTER TABLE [dbo].[KpiTargets]  WITH CHECK ADD  CONSTRAINT [FK_KpiTargets_ModifiedBy] FOREIGN KEY([ModifiedBy])
REFERENCES [dbo].[Users] ([UserId])
GO
ALTER TABLE [dbo].[KpiTargets] CHECK CONSTRAINT [FK_KpiTargets_ModifiedBy]
GO
ALTER TABLE [dbo].[KpiTargets]  WITH CHECK ADD  CONSTRAINT [FK_KpiTargets_Recruiter] FOREIGN KEY([RecruiterUserId])
REFERENCES [dbo].[Users] ([UserId])
GO
ALTER TABLE [dbo].[KpiTargets] CHECK CONSTRAINT [FK_KpiTargets_Recruiter]
GO
ALTER TABLE [dbo].[RequisitionPostings]  WITH CHECK ADD  CONSTRAINT [FK_RequisitionPostings_ModifiedBy] FOREIGN KEY([ModifiedBy])
REFERENCES [dbo].[Users] ([UserId])
GO
ALTER TABLE [dbo].[RequisitionPostings] CHECK CONSTRAINT [FK_RequisitionPostings_ModifiedBy]
GO
ALTER TABLE [dbo].[RequisitionPostings]  WITH CHECK ADD  CONSTRAINT [FK_RequisitionPostings_Portal] FOREIGN KEY([PortalId])
REFERENCES [dbo].[JobPortals] ([PortalId])
GO
ALTER TABLE [dbo].[RequisitionPostings] CHECK CONSTRAINT [FK_RequisitionPostings_Portal]
GO
ALTER TABLE [dbo].[RequisitionPostings]  WITH CHECK ADD  CONSTRAINT [FK_RequisitionPostings_Requisition] FOREIGN KEY([RequisitionId])
REFERENCES [dbo].[Requisitions] ([RequisitionId])
GO
ALTER TABLE [dbo].[RequisitionPostings] CHECK CONSTRAINT [FK_RequisitionPostings_Requisition]
GO
ALTER TABLE [dbo].[Requisitions]  WITH CHECK ADD  CONSTRAINT [FK_Requisitions_CreatedBy] FOREIGN KEY([CreatedBy])
REFERENCES [dbo].[Users] ([UserId])
GO
ALTER TABLE [dbo].[Requisitions] CHECK CONSTRAINT [FK_Requisitions_CreatedBy]
GO
ALTER TABLE [dbo].[Requisitions]  WITH CHECK ADD  CONSTRAINT [FK_Requisitions_ModifiedBy] FOREIGN KEY([ModifiedBy])
REFERENCES [dbo].[Users] ([UserId])
GO
ALTER TABLE [dbo].[Requisitions] CHECK CONSTRAINT [FK_Requisitions_ModifiedBy]
GO
ALTER TABLE [dbo].[Requisitions]  WITH CHECK ADD  CONSTRAINT [FK_Requisitions_Recruiter] FOREIGN KEY([RecruiterUserId])
REFERENCES [dbo].[Users] ([UserId])
GO
ALTER TABLE [dbo].[Requisitions] CHECK CONSTRAINT [FK_Requisitions_Recruiter]
GO
ALTER TABLE [dbo].[ScorecardRatings]  WITH CHECK ADD  CONSTRAINT [FK_Ratings_Scorecard] FOREIGN KEY([ScorecardId])
REFERENCES [dbo].[InterviewScorecards] ([ScorecardId])
GO
ALTER TABLE [dbo].[ScorecardRatings] CHECK CONSTRAINT [FK_Ratings_Scorecard]
GO
ALTER TABLE [dbo].[StatusHistory]  WITH CHECK ADD  CONSTRAINT [FK_StatusHistory_Application] FOREIGN KEY([ApplicationId])
REFERENCES [dbo].[CandidateApplications] ([ApplicationId])
GO
ALTER TABLE [dbo].[StatusHistory] CHECK CONSTRAINT [FK_StatusHistory_Application]
GO
ALTER TABLE [dbo].[StatusHistory]  WITH CHECK ADD  CONSTRAINT [FK_StatusHistory_ChangedBy] FOREIGN KEY([ChangedBy])
REFERENCES [dbo].[Users] ([UserId])
GO
ALTER TABLE [dbo].[StatusHistory] CHECK CONSTRAINT [FK_StatusHistory_ChangedBy]
GO
ALTER TABLE [dbo].[Users]  WITH CHECK ADD  CONSTRAINT [FK_Users_CreatedBy] FOREIGN KEY([CreatedBy])
REFERENCES [dbo].[Users] ([UserId])
GO
ALTER TABLE [dbo].[Users] CHECK CONSTRAINT [FK_Users_CreatedBy]
GO
ALTER TABLE [dbo].[Users]  WITH CHECK ADD  CONSTRAINT [FK_Users_ModifiedBy] FOREIGN KEY([ModifiedBy])
REFERENCES [dbo].[Users] ([UserId])
GO
ALTER TABLE [dbo].[Users] CHECK CONSTRAINT [FK_Users_ModifiedBy]
GO
ALTER TABLE [dbo].[Users]  WITH CHECK ADD  CONSTRAINT [FK_Users_Roles] FOREIGN KEY([RoleId])
REFERENCES [dbo].[Roles] ([RoleId])
GO
ALTER TABLE [dbo].[Users] CHECK CONSTRAINT [FK_Users_Roles]
GO
ALTER TABLE [dbo].[ApplicationRemarks]  WITH CHECK ADD  CONSTRAINT [CK_Remarks_Text] CHECK  ((len(ltrim(rtrim([RemarkText])))>(0)))
GO
ALTER TABLE [dbo].[ApplicationRemarks] CHECK CONSTRAINT [CK_Remarks_Text]
GO
ALTER TABLE [dbo].[AtsScoreRequests]  WITH CHECK ADD  CONSTRAINT [CK_AtsScore_DoneHasScore] CHECK  (([Status]<>'Done' OR [Score] IS NOT NULL))
GO
ALTER TABLE [dbo].[AtsScoreRequests] CHECK CONSTRAINT [CK_AtsScore_DoneHasScore]
GO
ALTER TABLE [dbo].[AtsScoreRequests]  WITH CHECK ADD  CONSTRAINT [CK_AtsScore_Score] CHECK  (([Score]>=(0) AND [Score]<=(100)))
GO
ALTER TABLE [dbo].[AtsScoreRequests] CHECK CONSTRAINT [CK_AtsScore_Score]
GO
ALTER TABLE [dbo].[AtsScoreRequests]  WITH CHECK ADD  CONSTRAINT [CK_AtsScore_Status] CHECK  (([Status]='Failed' OR [Status]='Done' OR [Status]='Processing' OR [Status]='Pending'))
GO
ALTER TABLE [dbo].[AtsScoreRequests] CHECK CONSTRAINT [CK_AtsScore_Status]
GO
ALTER TABLE [dbo].[AuditLog]  WITH CHECK ADD  CONSTRAINT [CK_AuditLog_Action] CHECK  (([Action]='Delete' OR [Action]='Update' OR [Action]='Create'))
GO
ALTER TABLE [dbo].[AuditLog] CHECK CONSTRAINT [CK_AuditLog_Action]
GO
ALTER TABLE [dbo].[CandidateApplications]  WITH CHECK ADD  CONSTRAINT [CK_Applications_CallDate] CHECK  (([CallStatusId]=(1) OR [CallDate] IS NOT NULL))
GO
ALTER TABLE [dbo].[CandidateApplications] CHECK CONSTRAINT [CK_Applications_CallDate]
GO
ALTER TABLE [dbo].[CandidateApplications]  WITH CHECK ADD  CONSTRAINT [CK_Applications_StageByScreening] CHECK  (([ScreeningStatusId]=(1) AND [StageId] IS NULL OR [ScreeningStatusId]=(2) AND [StageId] IS NOT NULL OR [ScreeningStatusId]=(3) AND [StageId]=(10)))
GO
ALTER TABLE [dbo].[CandidateApplications] CHECK CONSTRAINT [CK_Applications_StageByScreening]
GO
ALTER TABLE [dbo].[Candidates]  WITH CHECK ADD  CONSTRAINT [CK_Candidates_AltMobile] CHECK  (([AlternateMobile] like '[6-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9]'))
GO
ALTER TABLE [dbo].[Candidates] CHECK CONSTRAINT [CK_Candidates_AltMobile]
GO
ALTER TABLE [dbo].[Candidates]  WITH CHECK ADD  CONSTRAINT [CK_Candidates_Ctc] CHECK  (([CtcLpa]>(0)))
GO
ALTER TABLE [dbo].[Candidates] CHECK CONSTRAINT [CK_Candidates_Ctc]
GO
ALTER TABLE [dbo].[Candidates]  WITH CHECK ADD  CONSTRAINT [CK_Candidates_CtcRequired] CHECK  (([ExperienceYrs]=(0) OR [CtcLpa] IS NOT NULL))
GO
ALTER TABLE [dbo].[Candidates] CHECK CONSTRAINT [CK_Candidates_CtcRequired]
GO
ALTER TABLE [dbo].[Candidates]  WITH CHECK ADD  CONSTRAINT [CK_Candidates_Email] CHECK  (([Email] like '%_@_%._%'))
GO
ALTER TABLE [dbo].[Candidates] CHECK CONSTRAINT [CK_Candidates_Email]
GO
ALTER TABLE [dbo].[Candidates]  WITH CHECK ADD  CONSTRAINT [CK_Candidates_ExpectedCtc] CHECK  (([ExpectedCtcLpa]>(0)))
GO
ALTER TABLE [dbo].[Candidates] CHECK CONSTRAINT [CK_Candidates_ExpectedCtc]
GO
ALTER TABLE [dbo].[Candidates]  WITH CHECK ADD  CONSTRAINT [CK_Candidates_Experience] CHECK  (([ExperienceYrs]>=(0) AND [ExperienceYrs]<=(60)))
GO
ALTER TABLE [dbo].[Candidates] CHECK CONSTRAINT [CK_Candidates_Experience]
GO
ALTER TABLE [dbo].[Candidates]  WITH CHECK ADD  CONSTRAINT [CK_Candidates_Mobile] CHECK  (([Mobile] like '[6-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9]'))
GO
ALTER TABLE [dbo].[Candidates] CHECK CONSTRAINT [CK_Candidates_Mobile]
GO
ALTER TABLE [dbo].[Candidates]  WITH CHECK ADD  CONSTRAINT [CK_Candidates_RelevantExp] CHECK  (([RelevantExperienceYrs]>=(0) AND [RelevantExperienceYrs]<=(60)))
GO
ALTER TABLE [dbo].[Candidates] CHECK CONSTRAINT [CK_Candidates_RelevantExp]
GO
ALTER TABLE [dbo].[Candidates]  WITH CHECK ADD  CONSTRAINT [CK_Candidates_RelevantLeTotal] CHECK  (([RelevantExperienceYrs] IS NULL OR [RelevantExperienceYrs]<=[ExperienceYrs]))
GO
ALTER TABLE [dbo].[Candidates] CHECK CONSTRAINT [CK_Candidates_RelevantLeTotal]
GO
ALTER TABLE [dbo].[Candidates]  WITH CHECK ADD  CONSTRAINT [CK_Candidates_YearOfPassing] CHECK  (([YearOfPassing]>=(1970) AND [YearOfPassing]<=(2100)))
GO
ALTER TABLE [dbo].[Candidates] CHECK CONSTRAINT [CK_Candidates_YearOfPassing]
GO
ALTER TABLE [dbo].[Documents]  WITH CHECK ADD  CONSTRAINT [CK_Documents_DocType] CHECK  (([DocType]='JD' OR [DocType]='PAN' OR [DocType]='Resume'))
GO
ALTER TABLE [dbo].[Documents] CHECK CONSTRAINT [CK_Documents_DocType]
GO
ALTER TABLE [dbo].[Documents]  WITH CHECK ADD  CONSTRAINT [CK_Documents_OwnerDocType] CHECK  (([OwnerType]='Candidate' AND ([DocType]='PAN' OR [DocType]='Resume') OR [OwnerType]='Requisition' AND [DocType]='JD'))
GO
ALTER TABLE [dbo].[Documents] CHECK CONSTRAINT [CK_Documents_OwnerDocType]
GO
ALTER TABLE [dbo].[Documents]  WITH CHECK ADD  CONSTRAINT [CK_Documents_OwnerType] CHECK  (([OwnerType]='Requisition' OR [OwnerType]='Candidate'))
GO
ALTER TABLE [dbo].[Documents] CHECK CONSTRAINT [CK_Documents_OwnerType]
GO
ALTER TABLE [dbo].[Documents]  WITH CHECK ADD  CONSTRAINT [CK_Documents_Size] CHECK  (([SizeBytes]>=(1) AND [SizeBytes]<=(512000)))
GO
ALTER TABLE [dbo].[Documents] CHECK CONSTRAINT [CK_Documents_Size]
GO
ALTER TABLE [dbo].[EvaluationCriteria]  WITH CHECK ADD  CONSTRAINT [CK_Criteria_RoundType] CHECK  (([RoundType]='Client' OR [RoundType]='HR' OR [RoundType]='Managerial' OR [RoundType]='Technical'))
GO
ALTER TABLE [dbo].[EvaluationCriteria] CHECK CONSTRAINT [CK_Criteria_RoundType]
GO
ALTER TABLE [dbo].[InterviewEvents]  WITH CHECK ADD  CONSTRAINT [CK_Events_Type] CHECK  (([EventType]='Feedback' OR [EventType]='NoShow' OR [EventType]='Cancelled' OR [EventType]='Held' OR [EventType]='Edited' OR [EventType]='Rescheduled' OR [EventType]='Scheduled'))
GO
ALTER TABLE [dbo].[InterviewEvents] CHECK CONSTRAINT [CK_Events_Type]
GO
ALTER TABLE [dbo].[Interviews]  WITH CHECK ADD  CONSTRAINT [CK_Interviews_Duration] CHECK  (([DurationMin]>=(15) AND [DurationMin]<=(240)))
GO
ALTER TABLE [dbo].[Interviews] CHECK CONSTRAINT [CK_Interviews_Duration]
GO
ALTER TABLE [dbo].[Interviews]  WITH CHECK ADD  CONSTRAINT [CK_Interviews_Mode] CHECK  (([Mode]='Telephonic' OR [Mode]='Offline' OR [Mode]='Online'))
GO
ALTER TABLE [dbo].[Interviews] CHECK CONSTRAINT [CK_Interviews_Mode]
GO
ALTER TABLE [dbo].[Interviews]  WITH CHECK ADD  CONSTRAINT [CK_Interviews_Outcome] CHECK  (([Outcome]='Rejected' OR [Outcome]='On hold' OR [Outcome]='Further round' OR [Outcome]='Selected' OR [Outcome]='Not Recommend' OR [Outcome]='Recommend' OR [Outcome]='Strongly Recommend'))
GO
ALTER TABLE [dbo].[Interviews] CHECK CONSTRAINT [CK_Interviews_Outcome]
GO
ALTER TABLE [dbo].[Interviews]  WITH CHECK ADD  CONSTRAINT [CK_Interviews_Round] CHECK  (([StageId]=(13) OR [StageId]=(12) OR [StageId]=(6) OR [StageId]=(5) OR [StageId]=(4)))
GO
ALTER TABLE [dbo].[Interviews] CHECK CONSTRAINT [CK_Interviews_Round]
GO
ALTER TABLE [dbo].[Interviews]  WITH CHECK ADD  CONSTRAINT [CK_Interviews_RoundType] CHECK  (([RoundType]='Client' OR [RoundType]='HR' OR [RoundType]='Managerial' OR [RoundType]='Technical'))
GO
ALTER TABLE [dbo].[Interviews] CHECK CONSTRAINT [CK_Interviews_RoundType]
GO
ALTER TABLE [dbo].[Interviews]  WITH CHECK ADD  CONSTRAINT [CK_Interviews_Status] CHECK  (([Status]='NoShow' OR [Status]='Cancelled' OR [Status]='Completed' OR [Status]='Held' OR [Status]='Scheduled'))
GO
ALTER TABLE [dbo].[Interviews] CHECK CONSTRAINT [CK_Interviews_Status]
GO
ALTER TABLE [dbo].[InterviewScorecards]  WITH CHECK ADD  CONSTRAINT [CK_Scorecards_Overall] CHECK  (([OverallRating]>=(1) AND [OverallRating]<=(5)))
GO
ALTER TABLE [dbo].[InterviewScorecards] CHECK CONSTRAINT [CK_Scorecards_Overall]
GO
ALTER TABLE [dbo].[InterviewScorecards]  WITH CHECK ADD  CONSTRAINT [CK_Scorecards_Rec] CHECK  (([Recommendation]='Rejected' OR [Recommendation]='On hold' OR [Recommendation]='Further round' OR [Recommendation]='Selected' OR [Recommendation]='Not Recommend' OR [Recommendation]='Recommend' OR [Recommendation]='Strongly Recommend'))
GO
ALTER TABLE [dbo].[InterviewScorecards] CHECK CONSTRAINT [CK_Scorecards_Rec]
GO
ALTER TABLE [dbo].[JobDescriptions]  WITH CHECK ADD  CONSTRAINT [CK_JobDescriptions_Content] CHECK  ((len(ltrim(rtrim(isnull([KeySkills],N''))))>(0) OR len(ltrim(rtrim(isnull([Responsibilities],N''))))>(0)))
GO
ALTER TABLE [dbo].[JobDescriptions] CHECK CONSTRAINT [CK_JobDescriptions_Content]
GO
ALTER TABLE [dbo].[KpiTargets]  WITH CHECK ADD  CONSTRAINT [CK_KpiTargets_Code] CHECK  (([KpiCode]='ONBOARDED' OR [KpiCode]='SELECTED' OR [KpiCode]='SCHEDULED' OR [KpiCode]='SHORTLISTED' OR [KpiCode]='CONNECT_RATE' OR [KpiCode]='CALLS'))
GO
ALTER TABLE [dbo].[KpiTargets] CHECK CONSTRAINT [CK_KpiTargets_Code]
GO
ALTER TABLE [dbo].[KpiTargets]  WITH CHECK ADD  CONSTRAINT [CK_KpiTargets_Value] CHECK  (([TargetValue]>=(0)))
GO
ALTER TABLE [dbo].[KpiTargets] CHECK CONSTRAINT [CK_KpiTargets_Value]
GO
ALTER TABLE [dbo].[Requisitions]  WITH CHECK ADD  CONSTRAINT [CK_Requisitions_ClientName] CHECK  (([HireType]='Client' OR [ClientName] IS NULL))
GO
ALTER TABLE [dbo].[Requisitions] CHECK CONSTRAINT [CK_Requisitions_ClientName]
GO
ALTER TABLE [dbo].[Requisitions]  WITH CHECK ADD  CONSTRAINT [CK_Requisitions_EndDate] CHECK  (([Status]='Closed' AND [EndDate] IS NOT NULL AND [EndDate]>=[StartDate] OR [Status]<>'Closed' AND [EndDate] IS NULL))
GO
ALTER TABLE [dbo].[Requisitions] CHECK CONSTRAINT [CK_Requisitions_EndDate]
GO
ALTER TABLE [dbo].[Requisitions]  WITH CHECK ADD  CONSTRAINT [CK_Requisitions_HireType] CHECK  (([HireType]='Client' OR [HireType]='Internal'))
GO
ALTER TABLE [dbo].[Requisitions] CHECK CONSTRAINT [CK_Requisitions_HireType]
GO
ALTER TABLE [dbo].[Requisitions]  WITH CHECK ADD  CONSTRAINT [CK_Requisitions_Openings] CHECK  (([Openings]>=(1)))
GO
ALTER TABLE [dbo].[Requisitions] CHECK CONSTRAINT [CK_Requisitions_Openings]
GO
ALTER TABLE [dbo].[Requisitions]  WITH CHECK ADD  CONSTRAINT [CK_Requisitions_Status] CHECK  (([Status]='Closed' OR [Status]='On hold' OR [Status]='Open'))
GO
ALTER TABLE [dbo].[Requisitions] CHECK CONSTRAINT [CK_Requisitions_Status]
GO
ALTER TABLE [dbo].[ScorecardRatings]  WITH CHECK ADD  CONSTRAINT [CK_Ratings_Rating] CHECK  (([Rating]>=(1) AND [Rating]<=(5)))
GO
ALTER TABLE [dbo].[ScorecardRatings] CHECK CONSTRAINT [CK_Ratings_Rating]
GO
ALTER TABLE [dbo].[StatusHistory]  WITH CHECK ADD  CONSTRAINT [CK_StatusHistory_Field] CHECK  (([FieldName]='Stage' OR [FieldName]='Screening' OR [FieldName]='Call'))
GO
ALTER TABLE [dbo].[StatusHistory] CHECK CONSTRAINT [CK_StatusHistory_Field]
GO

-- Requisition codes (REQ-xxx) continue after the highest code already loaded, so new requisitions don't clash.
DECLARE @next int = (SELECT ISNULL(MAX(TRY_CAST(SUBSTRING(ReqCode, 5, 10) AS int)), 110) + 1 FROM dbo.Requisitions WHERE ReqCode LIKE 'REQ-%');
DECLARE @sql nvarchar(200) = N'ALTER SEQUENCE dbo.RequisitionCodeSeq RESTART WITH ' + CAST(@next AS nvarchar(10));
EXEC sp_executesql @sql;
GO

-- Check: row counts (compare with the same query on your PC)
SELECT (SELECT COUNT(*) FROM dbo.Users) AS Users,
       (SELECT COUNT(*) FROM dbo.PipelineStages) AS Stages,
       (SELECT COUNT(*) FROM dbo.Requisitions) AS Requisitions,
       (SELECT COUNT(*) FROM dbo.Candidates) AS Candidates,
       (SELECT COUNT(*) FROM dbo.Interviews) AS Interviews;
GO
SET NOEXEC OFF;
GO
