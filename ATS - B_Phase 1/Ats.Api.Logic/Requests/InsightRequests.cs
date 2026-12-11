namespace Ats.Api.Logic.Requests
{
    public class KpiTargetRequest
    {
        public int? RecruiterUserId { get; set; }
        public string? KpiCode { get; set; }
        public decimal? TargetValue { get; set; }
    }

    /// <summary>PUT /api/kpis/targets (HR Manager): monthly targets per recruiter and KPI.</summary>
    public class SaveKpiTargetsRequest
    {
        public List<KpiTargetRequest>? Targets { get; set; }
    }
}
