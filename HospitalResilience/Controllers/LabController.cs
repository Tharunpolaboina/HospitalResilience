using HospitalResilience.Models;
using HospitalResilience.Services;
using Microsoft.AspNetCore.Mvc;

namespace HospitalResilience.Controllers
{
    /// <summary>
    /// Main Lab API - Uses resilient LabService to fetch results
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    public class LabController : ControllerBase
    {
        private readonly LabService _labService;
        private readonly ILogger<LabController> _logger;

        public LabController(LabService labService, ILogger<LabController> logger)
        {
            _labService = labService;
            _logger = logger;
        }

        /// <summary>
        /// Get lab results for a patient with full resilience
        /// </summary>
        /// <remarks>
        /// This endpoint demonstrates Polly resilience patterns:
        /// - Retry: Automatically retries 3 times with exponential backoff
        /// - Timeout: Cancels if response takes more than 10 seconds
        /// - Circuit Breaker: Stops calling after 3 consecutive failures
        /// - Fallback: Returns cached or default data if service is down
        /// 
        /// Test by setting different failure modes first!
        /// </remarks>
        [HttpGet("results/{patientId}")]
        [ProducesResponseType(typeof(LabResult), StatusCodes.Status200OK)]
        public async Task<ActionResult<LabResult>> GetLabResults(int patientId)
        {
            _logger.LogInformation("====== Lab Results Request Started ======");
            _logger.LogInformation("Patient ID: {PatientId}", patientId);

            var stopwatch = System.Diagnostics.Stopwatch.StartNew();

            var result = await _labService.GetLabResultsAsync(patientId);

            stopwatch.Stop();

            _logger.LogInformation("====== Lab Results Request Completed ======");
            _logger.LogInformation("Total Time: {ElapsedMs}ms, Source: {Source}",
                stopwatch.ElapsedMilliseconds, result.Source);

            // Add custom header to show where data came from
            Response.Headers.Append("X-Data-Source", result.Source);
            Response.Headers.Append("X-Response-Time-Ms", stopwatch.ElapsedMilliseconds.ToString());

            return Ok(result);
        }

        /// <summary>
        /// Get current service health status
        /// </summary>
        [HttpGet("health")]
        [ProducesResponseType(typeof(ServiceStatus), StatusCodes.Status200OK)]
        public ActionResult<ServiceStatus> GetServiceHealth()
        {
            return Ok(LabService.Status);
        }

        /// <summary>
        /// Demo endpoint - Run multiple requests to see patterns in action
        /// </summary>
        /// <param name="count">Number of requests to make</param>
        [HttpPost("demo/{count}")]
        public async Task<ActionResult> RunDemo(int count = 5)
        {
            _logger.LogInformation("🎬 Starting demo with {Count} requests...", count);

            var results = new List<object>();

            for (int i = 1; i <= count; i++)
            {
                _logger.LogInformation("--- Request {Current}/{Total} ---", i, count);

                var stopwatch = System.Diagnostics.Stopwatch.StartNew();
                var result = await _labService.GetLabResultsAsync(100 + i);
                stopwatch.Stop();

                results.Add(new
                {
                    request = i,
                    patientId = 100 + i,
                    source = result.Source,
                    status = result.Status,
                    timeMs = stopwatch.ElapsedMilliseconds
                });

                // Small delay between requests
                await Task.Delay(500);
            }

            return Ok(new
            {
                message = $"Completed {count} requests",
                serviceStatus = LabService.Status,
                results = results
            });
        }
    }
}

