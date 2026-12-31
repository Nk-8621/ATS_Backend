namespace Ats.Api.Logic.Common.Constants
{
    /// <summary>Ids from 02_reference_data.sql used by the Interview Pipeline.</summary>
    public static class PipelineIds
    {
        public const byte ScreeningShortlisted = 2;
        /// <summary>Interview outcome (panel result) that ends the candidate's journey: no next round or stage but Rejected.
        /// "Not Recommend" since HR's feedback form (23 Dec); "Rejected" on feedback given before.</summary>
        public const string OutcomeRejected = "Rejected";
        public static bool IsRejectedOutcome(string? outcome) => outcome is OutcomeRejected or "Not Recommend";
        public const byte CallNotCalled = 1;
        public const byte CallConnected = 2;
        public const byte StageShortlisted = 1;
        public const byte StageSelected = 7;
        public const byte StageOffered = 8;
        public const byte StageJoined = 9;
        public const byte StageRejected = 10;

        public const byte StageScheduleInterview = 2;
        public const byte StageInterviewScheduled = 3;
        public const byte StageRound1 = 4;
        public const byte StageRound2 = 5;
        public const byte StageHrRound = 6;
        public const byte StageClientSubmitted = 11;
        public const byte StageClientRound1 = 12;
        public const byte StageClientRound2 = 13;

        /* The client stages (11-13) are alternatives to Interview Scheduled, Round 1 and Round 2: each pair shares one
           step (SortOrder) of the pipeline, and a candidate goes through only one stage of a pair. */
        public const byte FirstClientStage = StageClientSubmitted;
        public const byte LastClientStage = StageClientRound2;

        /// <summary>The bookable interview rounds, in pipeline order: the stages that have interviews and scorecards.</summary>
        public static readonly IReadOnlyList<byte> InterviewRounds = [StageRound1, StageClientRound1, StageRound2, StageClientRound2, StageHrRound];

        /// <summary>Number of interview steps (Round 1 / Client Round 1, Round 2 / Client Round 2, HR Round).</summary>
        public const int RoundLevels = 3;

        /// <summary>The interview step of a round stage (1-3), or 0 when the stage is not an interview round.</summary>
        public static int RoundLevel(byte stageId) => stageId switch
        {
            StageRound1 or StageClientRound1 => 1,
            StageRound2 or StageClientRound2 => 2,
            StageHrRound => 3,
            _ => 0
        };

        /// <summary>The round stages of one interview step: internal round first, client round second.</summary>
        public static IReadOnlyList<byte> RoundsAtLevel(int level) => level switch
        {
            1 => [StageRound1, StageClientRound1],
            2 => [StageRound2, StageClientRound2],
            3 => [StageHrRound],
            _ => []
        };

        /// <summary>The other stage of a pair (Interview Scheduled / Client Submitted, Round 1 / Client Round 1, Round 2 / Client Round 2).</summary>
        public static byte? Sibling(byte stageId) => stageId switch
        {
            StageInterviewScheduled => StageClientSubmitted,
            StageClientSubmitted => StageInterviewScheduled,
            StageRound1 => StageClientRound1,
            StageClientRound1 => StageRound1,
            StageRound2 => StageClientRound2,
            StageClientRound2 => StageRound2,
            _ => null
        };

        public static bool IsClientStage(byte stageId) => stageId is >= FirstClientStage and <= LastClientStage;

        /// <summary>
        /// The stages a candidate may move forward to from a stage (agreed 23 Dec: one stage at a time, every round mandatory).
        /// Rejected is always allowed and is not listed. The track is kept: Interview Scheduled leads to Round 1 and
        /// Client Submitted to Client Round 1. Same table as the frontend stageRules.ts.
        /// </summary>
        public static IReadOnlyList<byte> NextStages(byte? stageId) => stageId switch
        {
            null => [StageShortlisted],
            // Schedule Interview (2) is retired (23 Dec): Shortlisted goes straight to Interview Scheduled / Client Submitted.
            StageShortlisted or StageScheduleInterview => [StageInterviewScheduled, StageClientSubmitted],
            StageInterviewScheduled => [StageRound1],
            StageClientSubmitted => [StageClientRound1],
            StageRound1 or StageClientRound1 => [StageRound2, StageClientRound2],
            StageRound2 or StageClientRound2 => [StageHrRound],
            StageHrRound => [StageSelected],
            StageSelected => [StageOffered],
            StageOffered => [StageJoined],
            _ => []
        };

        /// <summary>
        /// True when a move goes forward past the next stage, skipping stages in between. Moves to Rejected, back moves and
        /// switches within a pair are not skips (those have their own rules).
        /// </summary>
        public static bool IsForwardSkip(byte? fromStageId, byte? fromSortOrder, byte toStageId, byte toSortOrder)
        {
            if (fromStageId == toStageId || toStageId == StageRejected) return false;
            if (NextStages(fromStageId).Contains(toStageId)) return false;
            var isBack = fromSortOrder is byte from && toSortOrder < from;
            var isPairSwitch = fromStageId is byte current && Sibling(current) == toStageId;
            return !isBack && !isPairSwitch;
        }

        /// <summary>Interview Scheduled / Client Submitted up to HR Round: the candidate is in interviews.</summary>
        public static bool IsInInterview(byte? stageId) =>
            stageId is >= StageInterviewScheduled and <= StageHrRound or >= FirstClientStage and <= LastClientStage;

        /// <summary>
        /// Shortlisted up to HR Round (client stages included): interviews can be booked. Booking Round 1 moves a
        /// Shortlisted candidate to Interview Scheduled / Client Submitted.
        /// </summary>
        public static bool IsInterviewPhase(byte? stageId) =>
            stageId is >= StageShortlisted and <= StageHrRound or >= FirstClientStage and <= LastClientStage;
    }

    public static class PipelineLimits
    {
        public const int Feedback = 2000;
        public const int MaxBulk = 200;
        /// <summary>CandidateApplications.SubmittedToClient length (16_submitted_to_client.sql).</summary>
        public const int ClientNameMax = 150;
    }

    public static class PipelineMessages
    {
        /// <summary>Agreed 23 Dec: Client Submitted and the client rounds only for requisitions hired for a client.</summary>
        public const string ClientHireOnly = "Client Submitted and client rounds are only for client-hire requisitions. This requisition is an in-house hire.";
        /// <summary>Cancel reason of the open interviews when a candidate is rejected (agreed 23 Dec).</summary>
        public const string CandidateRejected = "Candidate rejected";
        public const string CandidateDeleted = "Candidate deleted";
        /// <summary>Cancel reason of the rounds after the new stage when the HR Manager moves a candidate back, reopens or switches track.</summary>
        public const string StageChangedByHr = "Stage changed by HR Manager";
    }

    /// <summary>StatusHistory.FieldName values.</summary>
    public static class HistoryFields
    {
        public const string Call = "Call";
        public const string Screening = "Screening";
        public const string Stage = "Stage";
    }
}
