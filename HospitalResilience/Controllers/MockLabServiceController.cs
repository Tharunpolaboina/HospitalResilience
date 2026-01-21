using Microsoft.AspNetCore.Mvc;
using HospitalResilience.Models;

namespace HospitalResilience.Controllers
{
    /// <summary>
    /// MOCK SERVICE - Simulates an unreliable external Lab Processing Service
    /// This helps demonstrate Polly resilience patterns
    /// In real world, this would be a separate external service
    /// </summary>
    [Route("api/mock-lab-service")]
    [ApiController]
    public class MockLabServiceController : ControllerBase
    {
        // Static counter to simulate intermittent failures
        private static int _requestCount = 0;

        // Control the failure mode
        private static string _failureMode = "none"; // none, intermittent, slow, down

        /// <summary>
        /// Set the failure mode for testing
        /// </summary>
        /// <param name="mode">none, intermittent, slow, or down</param>
        [HttpPost("set-failure-mode/{mode}")]
        public ActionResult SetFailureMode(string mode)
        {
            _failureMode = mode.ToLower();
            _requestCount = 0; // Reset counter

            return Ok(new
            {
                message = $"Lab Service failure mode set to: {_failureMode}",
                description = mode switch
                {
                    "none" => "Service will work normally",
                    "intermittent" => "Service will fail every 2nd and 3rd request (simulates network glitches)",
                    "slow" => "Service will respond after 15 seconds (simulates overloaded server)",
                    "down" => "Service will always fail (simulates complete outage)",
                    _ => "Unknown mode"
                }
            });
        }

        /// <summary>
        /// Get current failure mode
        /// </summary>
        [HttpGet("status")]
        public ActionResult GetStatus()
        {
            return Ok(new
            {
                currentMode = _failureMode,
                requestCount = _requestCount
            });
        }

        /// <summary>
        /// Get lab results for a patient - this endpoint is UNRELIABLE based on failure mode
        /// </summary>
        [HttpGet("results/{patientId}")]
        public async Task<ActionResult<LabResult>> GetLabResults(int patientId)
        {
            _requestCount++;

            // Log the request
            Console.WriteLine($"[MOCK LAB SERVICE] Request #{_requestCount} for Patient {patientId} - Mode: {_failureMode}");

            switch (_failureMode)
            {
                case "intermittent":
                    // Fail on 2nd and 3rd requests of every 4 (simulates transient failures)
                    if (_requestCount % 4 == 2 || _requestCount % 4 == 3)
                    {
                        Console.WriteLine($"[MOCK LAB SERVICE] Simulating INTERMITTENT failure (request #{_requestCount})");
                        return StatusCode(503, new { error = "Service temporarily unavailable" });
                    }
                    break;

                case "slow":
                    // Respond after 15 seconds (longer than typical timeout)
                    Console.WriteLine($"[MOCK LAB SERVICE] ⏳ Simulating SLOW response (15 seconds)...");
                    await Task.Delay(15000); // 15 second delay
                    break;

                case "down":
                    // Always fail
                    Console.WriteLine($"[MOCK LAB SERVICE] Simulating service DOWN");
                    return StatusCode(503, new { error = "Lab Service is currently offline for maintenance" });
            }

            // Success response
            Console.WriteLine($"[MOCK LAB SERVICE] Returning results for Patient {patientId}");

            var result = new LabResult
            {
                Id = _requestCount,
                PatientId = patientId,
                PatientName = $"Patient {patientId}",
                TestType = "Complete Blood Count (CBC)",
                Result = "Normal",
                Details = "WBC: 7,500/μL, RBC: 5.0 M/μL, Hemoglobin: 14.5 g/dL, Platelets: 250,000/μL",
                TestDate = DateTime.Now.AddDays(-1),
                ResultDate = DateTime.Now,
                Status = "Completed",
                Source = "Live"
            };

            return Ok(result);
        }
    }
}
