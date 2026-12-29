using Ats.Api.Logic.Helpers;

namespace Ats.Api.Logic.Abstractions
{
    /// <summary>Sends "Generate" batches to the Data Science app.</summary>
    public interface IDsScoringClient
    {
        /// <summary>null = accepted; otherwise a short reason to show HR (the candidates are then marked Failed).</summary>
        Task<string?> SendBatchAsync(DsScoringBatch batch, CancellationToken ct);
    }
}
