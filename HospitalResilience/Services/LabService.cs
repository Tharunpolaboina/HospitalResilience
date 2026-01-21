using HospitalResilience.Models;
using System.Text.Json;

namespace HospitalResilience.Services
{
    /// <summary>
    /// Service that calls external Lab Processing Service WITH resilience patterns
    /// Uses Polly for Retry, Timeout, Circuit Breaker, and Fallback
    /// </summary>
    public class LabService
    {
        // HttpClient is injected with Polly policies already configured
        private readonly HttpClient _httpClient;
        private readonly ILogger<LabService> _logger;

        // Cache for fallback (in production, use Redis or similar)
        private static readonly Dictionary<int, LabResult> _cache = new();

        // Track service status for monitoring
        public static ServiceStatus Status { get; } = new ServiceStatus
        {
            ServiceName = "Lab Processing Service"
        };

        public LabService(HttpClient httpClient, ILogger<LabService> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
        }

        /// <summary>
        /// Get lab results for a patient WITH resilience
        /// - Retries 3 times with exponential backoff
        /// - Times out after 10 seconds
        /// - Circuit breaker prevents calling dead service
        /// - Falls back to cached data if all else fails
        /// </summary>
        public async Task<LabResult> GetLabResultsAsync(int patientId)
        {
            _logger.LogInformation("Fetching lab results for Patient {PatientId}", patientId);

            try
            {
                // Make the HTTP call - Polly policies are applied automatically!
                var response = await _httpClient.GetAsync($"results/{patientId}");

                if (response.IsSuccessStatusCode)
                {
                    var content = await response.Content.ReadAsStringAsync();
                    var result = JsonSerializer.Deserialize<LabResult>(content,
                        new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                    if (result != null)
                    {
                        // Update status
                        Status.SuccessCount++;
                        Status.Status = "Healthy";
                        Status.LastChecked = DateTime.Now;
                        Status.CircuitState = "Closed";

                        // Cache the result for future fallback
                        _cache[patientId] = result;

                        _logger.LogInformation("Successfully retrieved lab results for Patient {PatientId}", patientId);
                        return result;
                    }
                }

                // If we get here, response was not successful
                throw new HttpRequestException($"Lab service returned {response.StatusCode}");
            }
            catch (Exception ex)
            {
                // Update status
                Status.FailureCount++;
                Status.LastChecked = DateTime.Now;
                Status.LastError = ex.Message;

                _logger.LogWarning("Lab service call failed for Patient {PatientId}: {Error}",
                    patientId, ex.Message);

                // FALLBACK: Return cached data if available
                if (_cache.TryGetValue(patientId, out var cachedResult))
                {
                    _logger.LogInformation("Returning CACHED lab results for Patient {PatientId}", patientId);

                    cachedResult.Source = "Cached";
                    Status.Status = "Degraded";
                    return cachedResult;
                }

                // FALLBACK: Return a pending result
                _logger.LogWarning("Returning FALLBACK response for Patient {PatientId}", patientId);

                Status.Status = "Down";
                return new LabResult
                {
                    PatientId = patientId,
                    PatientName = $"Patient {patientId}",
                    TestType = "Pending",
                    Result = "Unavailable",
                    Details = "Lab results are temporarily unavailable. Please try again in a few minutes.",
                    Status = "Pending",
                    Source = "Fallback"
                };
            }
        }
    }
}
