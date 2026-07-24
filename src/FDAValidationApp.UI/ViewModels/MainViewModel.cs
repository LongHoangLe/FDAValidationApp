using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FDAValidationApp.Core.BusSniffers;
using FDAValidationApp.Core.CommandScript;
using FDAValidationApp.Core.Services;
using FDAValidationApp.Hardware;
using FDAValidationApp.Hardware.CAN;
using FDAValidationApp.Hardware.RS232;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.IO;
using System.Linq;
using System.Text;



using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Platform.Storage;
using FDAValidationApp.AI.AnomalyDetection;
using FDAValidationApp.AI.Models;

using System;
using System.Threading.Tasks;

namespace FDAValidationApp.UI.ViewModels
{
    public partial class MainViewModel : ViewModelBase
    {
        [ObservableProperty]
        private string _greeting = "FDA Validation Application";

        [ObservableProperty]
        private ObservableCollection<BusMessageViewModel> _capturedMessages = new ObservableCollection<BusMessageViewModel>();

        [ObservableProperty]
        private string _validationStatus = "Ready";

        [ObservableProperty]
        private double _validationSeverity;

        [ObservableProperty]
        private bool _isValidationRunning;

        [ObservableProperty]
        private string _selectedBusType = "CAN";

        [ObservableProperty]
        private string _canInterface = "can0";

        [ObservableProperty]
        private string _serialPortName = "COM1";

        [ObservableProperty]
        private int _serialBaudRate = 9600;

        [ObservableProperty]
        private string _tcpIpAddress = "127.0.0.1";

        [ObservableProperty]
        private int _tcpIpPort = 5000;

        [ObservableProperty]
        private double _aiSensitivity = 0.8;

        [ObservableProperty]
        private ObservableCollection<ITestScript> _availableTestScripts = new ObservableCollection<ITestScript>();

        [ObservableProperty]
        private ITestScript _selectedTestScript;

        // New properties for UI
        [ObservableProperty]
        private ObservableCollection<string> _busTypes = new ObservableCollection<string> { "CAN", "Serial", "TCP/IP" };

        [ObservableProperty]
        private ObservableCollection<int> _baudRates = new ObservableCollection<int> { 9600, 19200, 38400, 57600, 115200 };

        private ValidationOrchestrator _orchestrator;
        private BusAnomalyDetector _anomalyDetector;

        public MainViewModel()
        {
            InitializeAvailableTestScripts();
            InitializeAnomalyDetector();
            InitializeBusSniffer(); // Creates orchestrator with default settings
            SetupSelectedTestScriptWatcher();
        }

        private void SetupSelectedTestScriptWatcher()
        {
            // When selected test script changes, we need to update the orchestrator
            // We can't directly observe the property change in MVVM CommunityToolkit without extra work
            // Instead, we'll handle it in the setter via the generated code
            // The [ObservableProperty] generates a partial method OnSelectedTestScriptChanged that we can implement
        }

        partial void OnSelectedTestScriptChanged(ITestScript value)
        {
            // When the selected test script changes, update the orchestrator
            UpdateOrchestratorWithCurrentSettings();
        }

        partial void OnAiSensitivityChanged(double value)
        {
            // When AI sensitivity changes, update the anomaly detector and orchestrator
            InitializeAnomalyDetector();
            UpdateOrchestratorWithCurrentSettings();
            ValidationStatus = $"AI sensitivity updated to {AiSensitivity:P0}.";
        }

        private void InitializeAvailableTestScripts()
        {
            // Add some sample test scripts for demonstration
            AvailableTestScripts.Add(new SampleTestScript("DEMO_SCRIPT_001", "Demo script for validating basic device operations"));
            AvailableTestScripts.Add(new SampleTestScript("INFUSION_PUMP_001", "Infusion pump validation script"));
            AvailableTestScripts.Add(new SampleTestScript("VENTILATOR_001", "Ventilator safety check script"));
            SelectedTestScript = AvailableTestScripts.FirstOrDefault();
        }

        private void InitializeAnomalyDetector()
        {
            _anomalyDetector = new BusAnomalyDetector(sensitivity: AiSensitivity);
        }

        private void InitializeBusSniffer()
        {
            UpdateOrchestratorWithCurrentSettings();
        }

        private void UpdateOrchestratorWithCurrentSettings()
        {
            try
            {
                // Dispose existing orchestrator if any
                _orchestrator?.Dispose();

                IBusSniffer busSniffer = SelectedBusType switch
                {
                    "CAN" => BusSnifferFactory.CreateSniffer("CAN", CanInterface),
                    "Serial" => BusSnifferFactory.CreateSniffer("RS232", SerialPortName),
                    "TCP/IP" => BusSnifferFactory.CreateSniffer("TCP", $"{TcpIpAddress}:{TcpIpPort}"),
                    _ => throw new NotSupportedException($"Bus type {SelectedBusType} not supported")
                };

                _orchestrator = new ValidationOrchestrator(SelectedTestScript, busSniffer, _anomalyDetector);
            }
            catch (Exception ex)
            {
                // Fallback to a mock sniffer if hardware isn't available or configuration invalid
                ValidationStatus = $"Hardware init error: {ex.Message}. Using mock.";
                _orchestrator = new ValidationOrchestrator(SelectedTestScript, new MockBusSniffer(), _anomalyDetector);
            }
        }

        [RelayCommand]
        public async Task StartValidationAsyncCommand()
        {
            if (IsValidationRunning)
                return;

            IsValidationRunning = true;
            ValidationStatus = "Starting validation...";

            try
            {
                // Clear previous messages
                CapturedMessages.Clear();

                // Start the validation process
                var result = await _orchestrator.StartValidationAsync();

                // Update UI with results
                ValidationStatus = result.IsValid ? "Validation PASSED" : "Validation FAILED";
                ValidationSeverity = result.Severity;

                // Display captured messages
                foreach (var message in result.CapturedMessages)
                {
                    // Convert timestamp to local time for display
                    var viewModel = new BusMessageViewModel(message);
                    CapturedMessages.Add(viewModel);
                }
            }
            catch (Exception ex)
            {
                ValidationStatus = "Validation ERROR";
                ValidationSeverity = 1.0;
                // In a real app, we would log the exception
                System.Diagnostics.Debug.WriteLine($"Validation error: {ex}");
            }
            finally
            {
                IsValidationRunning = false;
            }
        }

        [RelayCommand]
        public void StopValidation()
        {
            // In a real implementation, we would cancel the validation process
            ValidationStatus = "Validation stopped by user";
            IsValidationRunning = false;
        }

        [RelayCommand]
        public void TrainAIModel()
        {
            // This would open a training mode where we run the script on a known good device
            // and capture the bus patterns to train the AI model
            ValidationStatus = "AI training mode - capturing normal operation data...";
            // In a real implementation, we would:
            // 1. Set orchestrator to training mode (not validation)
            // 2. Run the test script on a known good device
            // 3. Capture the bus messages
            // 4. Train the anomaly detector with those messages
            // For now, we'll simulate
            Task.Run(async () =>
            {
                // Simulate training process
                await Task.Delay(2000);
                // In reality, we would call _anomalyDetector.TrainPattern(SelectedTestScript.ScriptId, capturedMessages);
                // For demo purposes, we'll just show a message
                await Application.Current!.Dispatcher.InvokeAsync(() =>
                {
                    ValidationStatus = "AI training completed (simulated)";
                });
            });
        }

        [RelayCommand]
        public void SaveTestScript()
        {
            // Implementation for saving the current test script to file
            // For demo, we'll just show a message
            ValidationStatus = "Test script save functionality not implemented in this demo";
        }

        [RelayCommand]
        public void LoadTestScript()
        {
            // Implementation for loading a test script from file
            // For demo, we'll just show a message
            ValidationStatus = "Test script load functionality not implemented in this demo";
        }

        [RelayCommand]
        public void ClearLog()
        {
            CapturedMessages.Clear();
            ValidationStatus = "Log cleared";
        }

        [RelayCommand]
        public void CloseApplication()
        {
            // In a real app, we would close the main window
            // For now, we'll just exit the application
            if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                desktop.Shutdown();
            }
        }

        [RelayCommand]
        public void UpdateBusConfiguration()
        {
            // Reinitialize the bus sniffer with new configuration
            UpdateOrchestratorWithCurrentSettings();
            ValidationStatus = $"Bus configuration updated to {SelectedBusType}";
        }

        [RelayCommand]
        public void UpdateAISensitivity()
        {
            // Update the anomaly detector sensitivity
            InitializeAnomalyDetector();
            // Recreate orchestrator with new detector
            UpdateOrchestratorWithCurrentSettings();
            ValidationStatus = $"AI sensitivity updated to {AiSensitivity:P0}.";
        }

        [RelayCommand]
        public async Task SaveLog()
        {
            // Get the main window as the visual for TopLevel
            Window? window = null;
            if (Application.Current?.ApplicationLifetime is Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime desktop)
            {
                window = desktop.MainWindow;
            }


            // Call SaveFilePickerAsync to start the picker
            var saveDialog = await window.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Save Text File",
                DefaultExtension = "txt",
                FileTypeChoices = new[]
                {
                    new FilePickerFileType("Text Files")
                    {
                        Patterns = new[] { "*.txt" }
                    },
                    new FilePickerFileType("All Files")
                    {
                        Patterns = new[] { "*.*" }
                    }
                }
            });
            if (saveDialog == null)
            {
                ValidationStatus = "Save cancelled";
                return;
            }

            await using var sstream = await saveDialog.OpenWriteAsync();
            {
                try
                {
                    using var writer = new StreamWriter(sstream);
                    foreach (var vm in CapturedMessages)
                    {
                        string type = vm.MessageType == "Request" ? "Req" : "Resp";
                        var line = $"{vm.Timestamp} [{vm.Protocol}] {vm.Source} {type} {vm.Destination}: {vm.Payload}";
                        writer.WriteLine(line);
                    }
                    ValidationStatus = $"Log saved to {sstream}";
                }
                catch (Exception ex)
                {
                    ValidationStatus = $"Error saving log: {ex.Message}";
                }
            }

        }
        [RelayCommand]
        public void ClearMessages()
        {
            CapturedMessages.Clear();
            ValidationStatus = "Messages cleared";
        }
    }

    /// <summary>
    /// Sample test script for demonstration purposes
    /// </summary>
    internal class SampleTestScript : ITestScript
    {
        private readonly string _scriptId;
        private readonly string _description;

        public SampleTestScript(string scriptId, string description)
        {
            _scriptId = scriptId;
            _description = description;
        }

        public string ScriptId => _scriptId;
        public string Description => _description;

        public IEnumerable<ScriptStep> GetSteps()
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
                ExpectedResponses = new Dictionary<string, string>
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
    /// ViewModel for displaying bus messages in the UI
    /// </summary>
    public class BusMessageViewModel : ObservableObject
    {
        private readonly BusMessage _model;

        public BusMessageViewModel(BusMessage model)
        {
            _model = model;
        }

        public string Timestamp => _model.Timestamp.ToLocalTime().ToString("HH:mm:ss.fff");
        public string Protocol => _model.Protocol;
        public string Source => _model.SourceAddress;
        public string Destination => _model.DestinationAddress;
        public string MessageType => _model.IsRequest ? "Request" : "Response";
        public string Payload => BitConverter.ToString(_model.Payload);
    }

    /// <summary>
    /// Mock bus sniffer for when real hardware isn't available
    /// </summary>
    internal class MockBusSniffer : IBusSniffer
    {
        public string ProtocolType => "MOCK";
        public event EventHandler<BusMessageReceivedEventArgs>? MessageReceived;

        public void StartListening()
        {
            // Generate mock messages for demonstration
            Task.Run(async () =>
            {
                var random = new Random();
                while (!Disposed)
                {
                    await Task.Delay(200); // Generate a message every 200ms

                    var message = new BusMessage
                    {
                        Timestamp = DateTime.UtcNow,
                        Protocol = "MOCK",
                        Payload = new byte[4],
                        SourceAddress = "Simulator",
                        DestinationAddress = "Device",
                        IsRequest = random.Next(2) == 0
                    };

                    random.NextBytes(message.Payload);

                    MessageReceived?.Invoke(this, new BusMessageReceivedEventArgs(message));
                }
            });
        }

        private bool _disposed;
        private bool Disposed => _disposed;

        public void StopListening()
        {
            _disposed = true;
        }

        public Task<IEnumerable<BusMessage>> GetMessagesSince(DateTime since)
        {
            return Task.FromResult<IEnumerable<BusMessage>>(new List<BusMessage>());
        }

        public void Dispose()
        {
            _disposed = true;
        }
    }
}