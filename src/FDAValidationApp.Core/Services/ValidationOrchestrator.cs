using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FDAValidationApp.Core.CommandScript;
using FDAValidationApp.Core.BusSniffers;
using FDAValidationApp.Core.Services.AnomalyDetection;

namespace FDAValidationApp.Core.Services
{
    /// <summary>
    /// Orchestrates the validation process by coordinating script execution, bus monitoring, and AI analysis
    /// </summary>
    public class ValidationOrchestrator : IDisposable
    {
        private readonly ITestScript _currentScript;
        private readonly IBusSniffer _busSniffer;
        private readonly IAnomalyDetector _anomalyDetector;
        private readonly List<BusMessage> _capturedMessages;
        private readonly object _messagesLock;
        private bool _isValidating;
        private CancellationTokenSource _cancellationTokenSource;

        public ValidationOrchestrator(ITestScript script, IBusSniffer busSniffer, IAnomalyDetector anomalyDetector = null)
        {
            _currentScript = script ?? throw new ArgumentNullException(nameof(script));
            _busSniffer = busSniffer ?? throw new ArgumentNullException(nameof(busSniffer));
            _anomalyDetector = anomalyDetector ?? new DefaultAnomalyDetector(); // Fallback implementation
            _capturedMessages = new List<BusMessage>();
            _messagesLock = new object();
            
            // Subscribe to message received events
            _busSniffer.MessageReceived += BusSniffer_MessageReceived;
        }

        private void BusSniffer_MessageReceived(object sender, BusMessageReceivedEventArgs e)
        {
            lock (_messagesLock)
            {
                _capturedMessages.Add(e.Message);
            }
        }

        /// <summary>
        /// Starts the validation process for the current script
        /// </summary>
        public async Task<ValidationResult> StartValidationAsync(CancellationToken cancellationToken = default)
        {
            if (_isValidating)
                throw new InvalidOperationException("Validation is already in progress");

            _isValidating = true;
            _cancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            
            try
            {
                // Clear previous messages
                lock (_messagesLock)
                {
                    _capturedMessages.Clear();
                }
                
                // Start listening to the bus
                _busSniffer.StartListening();
                
                // Execute the test script (in a real app, this would send commands to the device)
                await ExecuteTestScriptAsync(_cancellationTokenSource.Token);
                
                // Give some time for any remaining responses
                await Task.Delay(500, _cancellationTokenSource.Token);
                
                // Stop listening
                _busSniffer.StopListening();
                
                // Analyze the captured messages
                var validationResult = await AnalyzeValidationResultsAsync(_cancellationTokenSource.Token);
                
                return validationResult;
            }
            finally
            {
                _isValidating = false;
                _cancellationTokenSource.Dispose();
            }
        }

        private async Task ExecuteTestScriptAsync(CancellationToken cancellationToken)
        {
            // In a real implementation, this would send commands to the medical device
            // based on the test script steps
            // For now, we'll simulate execution
            
            var steps = _currentScript.GetSteps().ToList();
            foreach (var step in steps)
            {
                if (cancellationToken.IsCancellationRequested)
                    break;
                    
                // Simulate sending command to device
                // In reality, this would use appropriate hardware interfaces
                await Task.Delay(step.ExpectedDuration, cancellationToken);
            }
        }

        private async Task<ValidationResult> AnalyzeValidationResultsAsync(CancellationToken cancellationToken)
        {
            BusMessage[] messagesSnapshot;
            lock (_messagesLock)
            {
                messagesSnapshot = _capturedMessages.ToArray();
            }

            // Perform anomaly detection
            var anomalyResult = await _anomalyDetector.DetectAnomaliesAsync(messagesSnapshot, _currentScript.ScriptId, cancellationToken);
            
            // Check against validation criteria
            var criteriaResult = CheckAgainstValidationCriteria(messagesSnapshot);
            
            // Combine results
            var isValid = !anomalyResult.IsAnomalyDetected && criteriaResult.IsValid;
            var severity = Math.Max(anomalyResult.Severity, criteriaResult.Severity);
            var reason = anomalyResult.IsAnomalyDetected ? anomalyResult.Reason : 
                       (!criteriaResult.IsValid ? criteriaResult.Reason : "Validation passed");
            
            return new ValidationResult
            {
                IsValid = isValid,
                Severity = severity,
                Reason = reason,
                CapturedMessages = messagesSnapshot.ToArray()
            };
        }

        private ValidationCriteriaResult CheckAgainstValidationCriteria(IEnumerable<BusMessage> messages)
        {
            var result = new ValidationCriteriaResult { IsValid = true };
            var criteria = _currentScript.GetValidationCriteria();
            
            // Check timing constraints
            if (messages.Any())
            {
                var firstMessage = messages.OrderBy(m => m.Timestamp).First();
                var lastMessage = messages.OrderBy(m => m.Timestamp).Last();
                var totalDuration = lastMessage.Timestamp - firstMessage.Timestamp;
                
                if (totalDuration > criteria.MaxAllowedDuration)
                {
                    result.IsValid = false;
                    result.Reason = $"Validation exceeded maximum allowed duration. Expected: {criteria.MaxAllowedDuration}, Actual: {totalDuration}";
                    result.Severity = 0.7;
                }
            }
            else
            {
                result.IsValid = false;
                result.Reason = "No messages captured during validation";
                result.Severity = 0.9;
            }
            
            return result;
        }

        public void Dispose()
        {
            _busSniffer.MessageReceived -= BusSniffer_MessageReceived;
            _busSniffer.StopListening();
            _cancellationTokenSource?.Dispose();
        }
    }

    /// <summary>
    /// Default anomaly detector implementation (used when none is provided)
    /// This provides basic validation without AI capabilities
    /// </summary>
    internal class DefaultAnomalyDetector : IAnomalyDetector
    {
        public void TrainPattern(string scriptId, IEnumerable<BusMessage> normalOperationMessages)
        {
            // No-op implementation for when AI is not available/configured
        }

        public Task<AnomalyDetectionResult> DetectAnomaliesAsync(IEnumerable<BusMessage> messages, string scriptId, CancellationToken cancellationToken = default)
        {
            // Always return no anomaly detected when AI is not available
            return Task.FromResult(new AnomalyDetectionResult
            {
                IsAnomalyDetected = false,
                Severity = 0.0,
                Reason = "Anomaly detection not available",
                DetectedAnomalies = new List<string>()
            });
        }
    }

    /// <summary>
    /// Result from validation criteria checking
    /// </summary>
    public class ValidationCriteriaResult
    {
        public bool IsValid { get; set; }
        public double Severity { get; set; }
        public string Reason { get; set; }
    }

    /// <summary>
    /// Complete validation result
    /// </summary>
    public class ValidationResult
    {
        public bool IsValid { get; set; }
        public double Severity { get; set; } // 0.0 to 1.0
        public string Reason { get; set; }
        public BusMessage[] CapturedMessages { get; set; }
    }
}
