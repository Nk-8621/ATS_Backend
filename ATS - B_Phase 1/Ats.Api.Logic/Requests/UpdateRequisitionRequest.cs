namespace Ats.Api.Logic.Requests
{
    /// <summary>PUT /api/requisitions/{id}: edit the role name, location and openings.</summary>
    public class UpdateRequisitionRequest
    {
        public string? Title { get; set; }
        public string? Location { get; set; }
        public int? Openings { get; set; }
    }
}
