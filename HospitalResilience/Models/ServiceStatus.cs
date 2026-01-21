namespace HospitalResilience.Models
{
    /// <summary>
    /// Tracks the health status of external services
    /// </summary>
    public class ServiceStatus
    {
        public string ServiceName { get; set; } = string.Empty;
        public string Status { get; set; } = "Unknown";           // Healthy, Degraded, Down
        public int SuccessCount { get; set; }
        public int FailureCount { get; set; }
        public DateTime LastChecked { get; set; }
        public string CircuitState { get; set; } = "Closed";      // Closed, Open, HalfOpen
        public string LastError { get; set; } = string.Empty;
    }
}
