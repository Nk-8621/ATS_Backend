using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Ats.Api.Logic.Abstractions;
using Ats.Api.Logic.Helpers;
using Ats.Api.Logic.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Ats.Api.Logic.Services
{
    /// <summary>POST {DsScoring:BaseUrl}/api/internal/ats/score-batch with X-ATS-Service-Key. No retries: HR clicks Retry.</summary>
    public sealed class DsScoringClient : IDsScoringClient
    {
        private const string HeaderName = "X-ATS-Service-Key";
        private readonly HttpClient _http;
        private readonly DsScoringOptions _options;
        private readonly ILogger<DsScoringClient> _log;

        public DsScoringClient(HttpClient http, IOptions<DsScoringOptions> options, ILogger<DsScoringClient> log)
        {
            _http = http;
            _options = options.Value;
            _log = log;
        }

        public async Task<string?> SendBatchAsync(DsScoringBatch batch, CancellationToken ct)
        {
            if (!_options.IsConfigured) return "DS scoring is switched on but DsScoring:ServiceKey / BaseUrl is not set.";

            using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(new Uri(_options.BaseUrl.TrimEnd('/') + "/"), "api/internal/ats/score-batch"))
            {
                Content = JsonContent.Create(batch)
            };
            request.Headers.Add(HeaderName, _options.ServiceKey);
            try
            {
                using var response = await _http.SendAsync(request, ct);
                if (response.StatusCode == HttpStatusCode.Accepted) return null;

                var detail = await ReadDetailAsync(response, ct);
                _log.LogWarning("DS app refused batch for requisition {ReqId}: {Status} {Detail}", batch.ReqId, (int)response.StatusCode, detail);
                return response.StatusCode switch
                {
                    HttpStatusCode.Unauthorized => "The DS app refused the service key.",
                    HttpStatusCode.NotFound => "One-click scoring is switched off in the DS app.",
                    HttpStatusCode.ServiceUnavailable => $"The DS app is not set up: {detail}",
                    HttpStatusCode.UnprocessableEntity => $"The DS app refused the request: {detail}",
                    _ => $"The DS app answered {(int)response.StatusCode}."
                };
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                if (ct.IsCancellationRequested) throw;
                _log.LogWarning(ex, "DS app not reachable at {BaseUrl}", _options.BaseUrl);
                return "The DS app is not reachable. Check that it is running, then click Retry.";
            }
        }

        private static async Task<string> ReadDetailAsync(HttpResponseMessage response, CancellationToken ct)
        {
            var text = await response.Content.ReadAsStringAsync(ct);
            try
            {
                using var doc = JsonDocument.Parse(text);
                if (doc.RootElement.ValueKind == JsonValueKind.Object && doc.RootElement.TryGetProperty("detail", out var d))
                    text = d.ValueKind == JsonValueKind.String ? d.GetString()! : d.ToString();
            }
            catch (JsonException) { }
            return text.Length > 200 ? text[..200] : text;
        }
    }
}
