namespace Ats.Api.Logic.Common.Constants
{
    public static class InterviewStatuses
    {
        public const string Scheduled = "Scheduled";
        /// <summary>The recruiter or HR Manager recorded that the interview took place; scorecards can now be added (13_interview_held.sql).</summary>
        public const string Held = "Held";
        public const string Completed = "Completed";
        public const string Cancelled = "Cancelled";
        public const string NoShow = "NoShow";
    }

    public static class InterviewModes
    {
        public const string Online = "Online";
        public const string Offline = "Offline";
        public const string Telephonic = "Telephonic";
        public static readonly string[] All = [Online, Offline, Telephonic];
    }

    public static class RoundTypes
    {
        public const string Technical = "Technical";
        public static readonly string[] All = ["Technical", "Managerial", "HR", "Client"];
    }

    public static class Recommendations
    {
        /// <summary>HR's feedback form (23 Dec), most cautious first: a tie between panel members goes to the earlier one.</summary>
        public static readonly string[] CautiousFirst = [NotRecommend, Recommend, StronglyRecommend];
        public const string StronglyRecommend = "Strongly Recommend";
        public const string Recommend = "Recommend";
        public const string NotRecommend = "Not Recommend";

        /// <summary>A scorecard given before 23 Dec (Selected / Further round / On hold / Rejected) counted as the new scale.</summary>
        public static string Current(string recommendation) => recommendation switch
        {
            "Rejected" => NotRecommend,
            "Selected" or "Further round" or "On hold" => Recommend,
            _ => recommendation
        };
    }

    public static class InterviewEventTypes
    {
        public const string Scheduled = "Scheduled";
        public const string Rescheduled = "Rescheduled";
        public const string Edited = "Edited";
        public const string Held = "Held";
        public const string Cancelled = "Cancelled";
        public const string NoShow = "NoShow";
        public const string Feedback = "Feedback";
    }

    public static class InterviewLimits
    {
        public const byte Round1StageId = 4;
        public const byte HrRoundStageId = 6;
        public const byte InterviewScheduledStageId = 3;
        public const int MinDuration = 15;
        public const int MaxDuration = 240;
        public const int MaxPanel = 5;
        public const int FirstStartHour = 9;
        public const int LastStartHour = 18;
        public const int Link = 500;
        public const int Location = 200;
        public const int Platform = 40;
        public const int Note = 1000;
        public const int Reason = 200;
        public const int Strengths = 1000;
        public const int Comments = 2000;
        public const int MinComments = 15;
        public const int Feedback = 2000;
    }
}
