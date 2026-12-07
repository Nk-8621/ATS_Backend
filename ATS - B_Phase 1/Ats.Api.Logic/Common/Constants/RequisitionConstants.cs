namespace Ats.Api.Logic.Common.Constants
{
    public static class RequisitionStatus
    {
        public const string Open = "Open";
        public const string OnHold = "On hold";
        public const string Closed = "Closed";

        public static readonly IReadOnlyList<string> All = [Open, OnHold, Closed];
    }

    /// <summary>Same limits as the database columns and the frontend.</summary>
    public static class RequisitionLimits
    {
        public const int TitleMax = 150;
        public const int LocationMax = 100;
        public const int OpeningsMin = 1;
        public const int OpeningsMax = 999;
    }

    public static class HireTypes
    {
        public const string Internal = "Internal";
        public const string Client = "Client";

        public static readonly IReadOnlyList<string> All = [Internal, Client];
    }

    public static class AuditActions
    {
        public const string EntityRequisition = "Requisition";
        public const string EntityJobDescription = "JobDescription";
        public const string EntityCandidate = "Candidate";
        public const string Create = "Create";
        public const string Update = "Update";
    }
}
