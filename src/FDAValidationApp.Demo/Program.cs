using System;
using System.Threading;
using System.Threading.Tasks;
using FDAValidationApp.Core.CommandScript;
using FDAValidationApp.Core.BusSniffers;
using FDAValidationApp.Core.Services.AnomalyDetection;
using FDAValidationApp.Core.Services;
using FDAValidationApp.Hardware.CAN;
using FDAValidationApp.Hardware.RS232;
using FDAValidationApp.AI.AnomalyDetection;

namespace FDAValidationApp.Demo
{
    /// <summary>
    /// Demonstration of the FDA Validation Application core functionality
    /// </summary>
    class Program
    {
        static async Task Main(string[] args)
        {
            Console.WriteLine("FDA Validation Application - Automated Test Oracle Demo");
            Console.WriteLine("=====================================================\n");
            
            // Create a test script (using our sample script from the UI layer conceptually)
            var testScript = new DemoTestScript("DEMO_SCRIPT_001", "Demo script for validating basic device operations");
            
            // Create a bus sniffer (we'll use the mock one for demonstration since we may not have hardware)
            // In a real application, you would use:
            // var busSniffer = BusSnifferFactory.CreateSniffer("CAN", "can0");
            var busSniffer = new MockBusSnifferForDemo("MOCK");
            
            // Create an anomaly detector (AI component)
            var anomalyDetector = new BusAnomalyDetector(sensitivity: 0.8);
            
            // Create the validation orchestrator that ties everything together
            using var orchestrator = new ValidationOrchestratorForDemo(testScript, busSniffer, anomalyDetector);
            
            Console.WriteLine($"Test Script: {testScript.Description}");
            Console.WriteLine($"Script ID: {testScript.ScriptId}");
            Console.WriteLine($"Number of Steps: {testScript.GetSteps().Count()}");
            Console.WriteLine();
            
            // Train the AI model with some "normal" operation data (simulated)
            Console.WriteLine("Training AI model with normal operation data...");
            await TrainModelWithNormalData(anomalyDetector, testScript.ScriptId);
            Console.WriteLine("AI model training completed.\n");
            
            // Run the validation
            Console.WriteLine("Starting validation process...");
            var cts = new CancellationTokenSource();
            
            try
            {
                // Run validation with a timeout
                var validationTask = orchestrator.StartValidationAsync(cts.Token);
                
                // Simulate letting it run for 10 seconds or until completion
                if (await Task.WhenAny(validationTask, Task.Delay(TimeSpan.FromSeconds(10))) == validationTask)
                {
                    var result = await validationTask;
                    DisplayValidationResult(result);
                }
                else
                {
                    Console.WriteLine("Validation timed out after 10 seconds.");
                    cts.Cancel();
                }
            }
            catch (OperationCanceledException)
            {
                Console.WriteLine("Validation was cancelled.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error during validation: {ex.Message}");
            }
            
            Console.WriteLine("\nDemo completed.");
        }
        
        private static async Task TrainModelWithNormalData(IAnomalyDetector detector, string scriptId)
        {
            // In a real application, we would collect data from a known-good device
            // For this demo, we'll simulate some normal operation data
            
            var normalMessages = GenerateNormalOperationMessages();
            
            // Train the detector
            detector.TrainPattern(scriptId, normalMessages);
            
            // Simulate some processing time
            await Task.Delay(500);
        }
        
        private static System.Collections.Generic.IEnumerable<BusMessage> GenerateNormalOperationMessages()
        {
            // Generate some sample messages that represent normal device operation
            var messages = new System.Collections.Generic.List<BusMessage>();
            var random = new Random();
            
            // Simulate a sequence of messages for our demo script
            // INITIALIZE command -> ACK response
            messages.Add(new BusMessage
            {
                Timestamp = DateTime.UtcNow.AddSeconds(-10),
                Protocol = "MOCK",
                Payload = System.Text.Encoding.ASCII.GetBytes("ACK"),
                SourceAddress = "Device",
                DestinationAddress = "Controller",
                IsRequest = false
            });
            
            // SELF_TEST command -> PASS response
            messages.Add(new BusMessage
            {
                Timestamp = DateTime.UtcNow.AddSeconds(-8),
                Protocol = "MOCK",
                Payload = System.Text.Encoding.ASCII.GetBytes("PASS"),
                SourceAddress = "Device",
                DestinationAddress = "Controller",
                IsRequest = false
            });
            
            // READ_SENSOR command -> VALUE response
            messages.Add(new BusMessage
            {
                Timestamp = DateTime.UtcNow.AddSeconds(-6),
                Protocol = "MOCK",
                Payload = System.Text.Encoding.ASCII.GetBytes("VALUE 25.5"),
                SourceAddress = "Device",
                DestinationAddress = "Controller",
                IsRequest = false
            });
            
            return messages;
        }
        
        private static void DisplayValidationResult(ValidationResult result)
        {
            Console.WriteLine("\nValidation Results:");
            Console.WriteLine("------------------");
            Console.WriteLine($"Status: {(result.IsValid ? "PASSED" : "FAILED")}");
            Console.WriteLine($"Severity: {result.Severity:F2} (0.0 = none, 1.0 = severe)");
            Console.WriteLine($"Reason: {result.Reason}");
            Console.WriteLine($"Messages Captured: {result.CapturedMessages.Length}");
            
            if (result.CapturedMessages.Any())
            {
                Console.WriteLine("\nCaptured Messages:");
                foreach (var msg in result.CapturedMessages.Take(5)) // Show first 5 messages
                {
                    Console.WriteLine($"  [{msg.Timestamp:HH:mm:ss.fff}] {msg.Protocol} " +
                                  $"{msg.SourceAddress}->{msg.DestinationAddress} " +
                                  $"{(msg.IsRequest ? "REQ" : "RESP")} " +
                                  $"[{BitConverter.ToString(msg.Payload)}]");
                }
                
                if (result.CapturedMessages.Length > 5)
                {
                    Console.WriteLine($"  ... and {result.CapturedMessages.Length - 5} more messages");
                }
            }
        }
    }
    
    // Demo implementations of our interfaces for the console application
    
    /// <summary>
    /// Demo test script implementation
    /// </summary>
    public class DemoTestScript : ITestScript
    {
        private readonly string _scriptId;
        private readonly string _description;
        
        public DemoTestScript(string scriptId, string description)
        {
            _scriptId = scriptId;
            _description = description;
        }
        
        public string ScriptId => _scriptId;
        public string Description => _description;
        
        public System.Collections.Generic.IEnumerable<ScriptStep> GetSteps()
        {
            yield return new ScriptStep
            {
                StepNumber = 1,
                Command = "INITIALIZE",
                Parameters = "",
                ExpectedDuration = TimeSpan.FromSeconds(2),
                ExpectedResponse = "ACK"
            };
            
            yield return new ScriptStep
            {
                StepNumber = 2,
                Command = "SELF_TEST",
                Parameters = "",
                ExpectedDuration = TimeSpan.FromSeconds(5),
                ExpectedResponse = "PASS"
            };
            
            yield return new ScriptStep
            {
                StepNumber = 3,
                Command = "READ_SENSOR",
                Parameters = "TEMPERATURE",
                ExpectedDuration = TimeSpan.FromSeconds(1),
                ExpectedResponse = "VALUE"
            };
        }
        
        public ValidationCriteria GetValidationCriteria()
        {
            return new ValidationCriteria
            {
                MaxAllowedDuration = TimeSpan.FromSeconds(10),
                ExpectedResponses = new System.Collections.Generic.Dictionary<string, string>
                {
                    { "INITIALIZE", "ACK" },
                    { "SELF_TEST", "PASS" },
                    { "READ_SENSOR", "VALUE" }
                },
                RequiresExactMatch = true
            };
        }
    }
    
    /// <summary>
    /// Demo validation orchestrator (simplified version)
    /// </summary>
    public class ValidationOrchestratorForDemo : IDisposable
    {
        private readonly ITestScript _currentScript;
        private readonly IBusSniffer _busSniffer;
        private readonly IAnomalyDetector _anomalyDetector;
        private readonly System.Collections.Generic.List<BusMessage> _capturedMessages;
        private readonly object _messagesLock;
        private bool _isValidating;
        
        public ValidationOrchestratorForDemo(
            ITestScript script, 
            IBusSniffer busSniffer, 
            IAnomalyDetector anomalyDetector)
        {
            _currentScript = script ?? throw new System.ArgumentNullException(nameof(script));
            _busSniffer = busSniffer ?? throw new System.ArgumentNullException(nameof(busSniffer));
            _anomalyDetector = anomalyDetector ?? throw new System.ArgumentNullException(nameof(anomalyDetector));
            _capturedMessages = new System.Collections.Generic.List<BusMessage>();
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
        
        public async Task<ValidationResult> StartValidationAsync(System.Threading.CancellationToken cancellationToken = default)
        {
            if (_isValidating)
                throw new System.InvalidOperationException("Validation is already in progress");
            
            _isValidating = true;
            
            try
            {
                // Clear previous messages
                lock (_messagesLock)
                {
                    _capturedMessages.Clear();
                }
                
                // Start listening to the bus
                _busSniffer.StartListening();
                
                // Execute the test script (simulated)
                await ExecuteTestScriptAsync(cancellationToken);
                
                // Give some time for any remaining responses
                await System.Threading.Tasks.Task.Delay(500, cancellationToken);
                
                // Stop listening
                _busSniffer.StopListening();
                
                // Analyze the captured messages
                var validationResult = await AnalyzeValidationResultsAsync(cancellationToken);
                
                return validationResult;
            }
            finally
            {
                _isValidating = false;
            }
        }
        
        private async Task ExecuteTestScriptAsync(System.Threading.CancellationToken cancellationToken)
        {
            // Simulate sending commands to the device
            var steps = _currentScript.GetSteps().ToList();
            foreach (var step in steps)
            {
                if (cancellationToken.IsCancellationRequested)
                    break;
                    
                // Simulate sending command to device
                await System.Threading.Tasks.Task.Delay(step.ExpectedDuration, cancellationToken);
                
                // In a real implementation, this would send actual commands to the hardware
                // For demo, we're just letting the bus sniffer generate mock messages
            }
        }
        
        private async Task<ValidationResult> AnalyzeValidationResultsAsync(System.Threading.CancellationToken cancellationToken)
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
            var severity = System.Math.Max(anomalyResult.Severity, criteriaResult.Severity);
            var reason = anomalyResult.IsAnomalyDetected ? anomalyResult.Reason : 
                       (!criteriaResult.IsValid ? criteriaResult.Reason : "Validation passed");
            
            return new ValidationResult
            {
                IsValid = isValid,
                Severity = severity,
                Reason = reason,
                CapturedMessages = messagesSnapshot
            };
        }
        
        private ValidationCriteriaResult CheckAgainstValidationCriteria(System.Collections.Generic.IEnumerable<BusMessage> messages)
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
        }
    }
    
    /// <summary>
    /// Mock bus sniffer for demonstration when real hardware isn't available
    /// </summary>
    public class MockBusSnifferForDemo : IBusSniffer
    {
        public string ProtocolType { get; }
        public event EventHandler<BusMessageReceivedEventArgs> MessageReceived;
        private readonly System.Threading.Timer _timer;
        private readonly System.Random _random;
        private bool _isDisposed;
        
        public MockBusSnifferForDemo(string protocolType)
        {
            ProtocolType = protocolType;
            _random = new System.Random();
            
            // Set up a timer to generate mock messages periodically
            _timer = new System.Threading.Timer(_ => GenerateMockMessage(), null, 
                                                System.TimeSpan.FromSeconds(0.5), 
                                                System.TimeSpan.FromSeconds(0.5));
        }
        
        private void GenerateMockMessage()
        {
            if (_isDisposed) return;
            
            // Generate a mock message every 500ms
            var message = new BusMessage
            {
                Timestamp = DateTime.UtcNow,
                Protocol = ProtocolType,
                Payload = new byte[4],
                SourceAddress = "Simulator",
                DestinationAddress = "Device",
                IsRequest = _random.Next(2) == 0
            };
            
            _random.NextBytes(message.Payload);
            
            MessageReceived?.Invoke(this, new BusMessageReceivedEventArgs(message));
        }
        
        public void StartListening()
        {
            // Timer already started in constructor
        }
        
        public void StopListening()
        {
            // Timer continues running but we could dispose it if needed
        }
        
        public System.Threading.Tasks.Task<System.Collections.Generic.IEnumerable<BusMessage>> GetMessagesSince(System.DateTime since)
        {
            // In a real implementation, this would query a buffer or database
            return System.Threading.Tasks.Task.FromResult<System.Collections.Generic.IEnumerable<BusMessage>>(new System.Collections.Generic.List<BusMessage>());
        }
        
        public void Dispose()
        {
            _isDisposed = true;
            _timer.Dispose();
        }
    }
}
