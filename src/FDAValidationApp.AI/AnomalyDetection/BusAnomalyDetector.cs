using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FDAValidationApp.AI.Models;
using FDAValidationApp.Core.BusSniffers;
using FDAValidationApp.Core.Services.AnomalyDetection;

namespace FDAValidationApp.AI.AnomalyDetection
{
    /// <summary>
    /// Detects anomalies in bus communication patterns using AI models
    /// Implements the IAnomalyDetector interface for dependency injection
    /// </summary>
    public class BusAnomalyDetector : IAnomalyDetector
    {
        private readonly Dictionary<string, BusPattern> _learnedPatterns;
        private readonly double _sensitivity;

        public BusAnomalyDetector(double sensitivity = 0.8)
        {
            _learnedPatterns = new Dictionary<string, BusPattern>();
            _sensitivity = sensitivity;
        }

        /// <summary>
        /// Trains the detector with a new pattern from known good device operation
        /// </summary>
        public void TrainPattern(string scriptId, IEnumerable<BusMessage> normalOperationMessages)
        {
            // Convert the messages to our internal BusPattern format
            var pattern = CreatePatternFromMessages(scriptId, normalOperationMessages);
            
            if (_learnedPatterns.ContainsKey(pattern.PatternId))
            {
                _learnedPatterns[pattern.PatternId] = pattern;
            }
            else
            {
                _learnedPatterns.Add(pattern.PatternId, pattern);
            }
        }

        /// <summary>
        /// Analyzes a sequence of bus messages for anomalies
        /// </summary>
        public async Task<AnomalyDetectionResult> DetectAnomaliesAsync(IEnumerable<BusMessage> messages, string scriptId, CancellationToken cancellationToken = default)
        {
            // Check for cancellation
            cancellationToken.ThrowIfCancellationRequested();
            
            var result = new AnomalyDetectionResult { IsAnomalyDetected = false };
            
            // Find patterns associated with this script
            var relevantPatterns = _learnedPatterns.Values
                .Where(p => p.AssociatedScriptId == scriptId)
                .ToList();

            if (!relevantPatterns.Any())
            {
                result.Reason = "No learned pattern found for this script";
                return result;
            }

            // Check each pattern for anomalies
            foreach (var pattern in relevantPatterns)
            {
                // Check for cancellation during processing
                cancellationToken.ThrowIfCancellationRequested();
                
                var patternResult = CheckPatternAgainstMessages(messages, pattern);
                if (patternResult.IsAnomalyDetected)
                {
                    result.IsAnomalyDetected = true;
                    result.DetectedAnomalies.AddRange(patternResult.DetectedAnomalies);
                    result.Severity = Math.Max(result.Severity, patternResult.Severity);
                }
            }

            return result;
        }

        // Private helper methods (same as before but adjusted for interface compatibility)
        private BusPattern CreatePatternFromMessages(string scriptId, IEnumerable<BusMessage> messages)
        {
            // In a real implementation, this would use machine learning to extract patterns
            // For now, we'll create a simplified pattern based on the message sequences
            
            var pattern = new BusPattern
            {
                PatternId = Guid.NewGuid().ToString(),
                AssociatedScriptId = scriptId
            };
            
            // Group messages by simple characteristics for demo purposes
            var messageList = messages.ToList();
            if (messageList.Any())
            {
                // Create a simple sequence from all messages
                var sequence = new BusMessageSequence
                {
                    Messages = messageList,
                    MaxTotalDuration = TimeSpan.FromSeconds(30) // Default timeout
                };
                
                pattern.ExpectedSequences.Add(sequence);
            }
            
            return pattern;
        }

        private AnomalyDetectionResult CheckPatternAgainstMessages(IEnumerable<BusMessage> messages, BusPattern pattern)
        {
            var result = new AnomalyDetectionResult { IsAnomalyDetected = false };
            
            // Convert to list for easier processing
            var messageList = messages.ToList();
            
            // Check each expected sequence in the pattern
            foreach (var expectedSequence in pattern.ExpectedSequences)
            {
                var sequenceResult = CheckSequenceAgainstMessages(messageList, expectedSequence, pattern);
                if (sequenceResult.IsAnomalyDetected)
                {
                    result.IsAnomalyDetected = true;
                    result.DetectedAnomalies.AddRange(sequenceResult.DetectedAnomalies);
                    result.Severity = Math.Max(result.Severity, sequenceResult.Severity);
                }
            }

            return result;
        }

        private AnomalyDetectionResult CheckSequenceAgainstMessages(List<BusMessage> messages, BusMessageSequence expectedSequence, BusPattern pattern)
        {
            var result = new AnomalyDetectionResult { IsAnomalyDetected = false };
            
            // Simple implementation: check if we have enough messages
            if (messages.Count < expectedSequence.Messages.Count)
            {
                result.IsAnomalyDetected = true;
                result.Reason = "Insufficient messages received";
                result.Severity = 0.8;
                return result;
            }

            // In a real implementation, we would do more sophisticated pattern matching
            // including timing checks, payload validation, etc.
            
            return result;
        }
    }
}
