namespace Ats.Api.Logic.Common.Constants
{
    /// <summary>Ids from 02_reference_data.sql used by the Interview Pipeline.</summary>
    public static class PipelineIds
    {
        public const byte ScreeningShortlisted = 2;
        public const byte CallNotCalled = 1;
        public const byte CallConnected = 2;
        public const byte StageShortlisted = 1;
        public const byte StageSelected = 7;
        public const byte StageOffered = 8;
        public const byte StageJoined = 9;
        public const byte StageRejected = 10;

        /// <summary>Round 1, Round 2, HR Round: the stages that have an interview date/time and feedback.</summary>
        public static readonly IReadOnlyList<byte> InterviewRounds = [4, 5, 6];
    }

    public static class PipelineLimits
    {
        public const int Feedback = 2000;
        public const int MaxBulk = 200;
    }

    /// <summary>StatusHistory.FieldName values.</summary>
    public static class HistoryFields
    {
        public const string Call = "Call";
        public const string Screening = "Screening";
        public const string Stage = "Stage";
    }
}
