using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FDAValidationApp.Core.BusSniffers;

namespace FDAValidationApp.Core.Services.AnomalyDetection
{
    /// <summary>
    /// Interface for detecting anomalies in bus communication patterns
    /// </summary>
    public interface IAnomalyDetector
    {
        /// <summary>
        /// Trains the detector with normal operation patterns from a known good device
        /// </summary>
        void TrainPattern(string scriptId, IEnumerable<BusMessage> normalOperationMessages);
        
        /// <summary>
        /// Analyzes a sequence of bus messages for anomalies against learned patterns
        /// </summary>
        Task<AnomalyDetectionResult> DetectAnomaliesAsync(IEnumerable<BusMessage> messages, string scriptId, CancellationToken cancellationToken = default);
    }

    /// <summary>
    /// Results from anomaly detection
    /// </summary>
    public class AnomalyDetectionResult
    {
        public bool IsAnomalyDetected { get; set; }
        public double Severity { get; set; } // 0.0 to 1.0
        public string Reason { get; set; }
        public List<string> DetectedAnomalies { get; set; } = new List<string>();
    }
}
