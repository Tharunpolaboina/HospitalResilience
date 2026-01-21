namespace HospitalResilience.Models
{
    /// <summary>
    /// Represents a lab test result for a patient
    /// </summary>
    public class LabResult
    {
        public int Id { get; set; }
        public int PatientId { get; set; }
        public string PatientName { get; set; } = string.Empty;
        public string TestType { get; set; } = string.Empty;      // Blood Test, Urine Test, etc.
        public string Result { get; set; } = string.Empty;        // Normal, Abnormal, Pending
        public string Details { get; set; } = string.Empty;       // Detailed findings
        public DateTime TestDate { get; set; }
        public DateTime? ResultDate { get; set; }
        public string Status { get; set; } = "Pending";           // Pending, Completed, Failed
        public string Source { get; set; } = "Live";              // Live, Cached, Fallback
    }
}
