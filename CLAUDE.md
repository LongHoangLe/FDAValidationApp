# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Development Commands

### Building the Solution
```bash
dotnet build
```
Builds the entire solution. Individual projects can be built with `dotnet build <project_path>`.

### Running the Application
To run the main FDA Validation Application UI:
```bash
dotnet run --project src/FDAValidationApp.UI/FDAValidationApp.UI.csproj
```
To run the demo console application (for testing core functionality without UI):
```bash
dotnet run --project src/FDAValidationApp.Demo/FDAValidationApp.Demo.csproj
```

### Running Tests
Currently, there are no separate test projects. Unit tests may exist within the main projects or can be added in the future. If test projects are added, they can be run with:
```bash
dotnet test
```

### Running a Specific Test
If using a testing framework like xUnit or NUnit, individual tests can be run with:
```bash
dotnet test --filter "FullyQualifiedTestName~<TestName>"
```

### Code Formatting
The project follows default .NET coding conventions. To format code, ensure `.editorconfig` is present (or add one) and use:
```bash
dotnet format
```

## Project Structure and Architecture

The solution follows a modular, decoupled .NET 9.0 MVVM architecture as detailed in the README.md. Here's a high-level overview of the main components:

### Core Library (`FDAValidationApp.Core`)
Contains fundamental interfaces, models, and services used across the application.
Key folders:
- `CommandScript`: Defines test scripts (`ITestScript`), steps (`ScriptStep`), and validation criteria (`ValidationCriteria`).
- `BusSniffers`: Interface for hardware bus sniffers (`IBusSniffer`).
- `Models`: Data models like `DeviceInfo`.
- `Services`: Orchestration logic (e.g., `ValidationOrchestrator`).

### Hardware Abstraction (`FDAValidationApp.Hardware`)
Implements protocol-specific bus sniffers for capturing hardware communication.
Current implementations:
- `CAN/CanBusSniffer.cs`: SocketCAN-based CAN bus listener.
- `RS232/SerialPortSniffer.cs`: Serial port listener for RS-232/RS-485.
- `BusSnifferFactory.cs`: Factory for creating appropriate sniffer instances.
Each protocol implements the `IBusSniffer` interface from Core.

### AI Engine (`FDAValidationApp.AI`)
Handles pattern recognition and anomaly detection for bus communications.
Key components:
- `Models/BusPattern.cs`: Data structures for learned communication patterns.
- `AnomalyDetection/BusAnomalyDetector.cs`: Core anomaly detection logic.
- `Training/`: Planned components for model training from golden device data.

### User Interface (`FDAValidationApp.UI`)
Avalonia-based cross-platform MVVM application.
Follows MVVM pattern with:
- `Views/`: XAML views (e.g., `MainWindow.xaml`).
- `ViewModels/`: View models (e.g., `MainViewModel.cs`).
- `Models/`: UI-specific models.
- `Services/`: UI services (if any).
Provides real-time validation status, bus monitoring, and AI model management.

### Demo Application (`FDAValidationApp.Demo`)
Console application demonstrating core functionality without UI dependencies.
Useful for testing and understanding the core orchestration flow.
Shows integration of core libraries with hardware sniffers and AI detector.

### Test Application (`TestApp`)
Simple Avalonia demo application likely used for UI framework testing.
Contains basic Avalonia boilerplate (main window, view model with greeting).

## Key Architectural Patterns

1. **Dependency Injection**: Core services are designed to be injectable (interfaces for `IBusSniffer`, `ITestScript`, `IAnomalyDetector`).
2. **MVVM Pattern**: UI strictly follows Model-View-ViewModel separation using Avalonia and CommunityToolkit.Mvvm.
3. **Protocol Abstraction**: Hardware communication is abstracted behind `IBusSniffer`, allowing new protocols by implementing this interface.
4. **Pipeline Architecture**: Validation orchestration follows a clear pipeline:
   - Load test script
   - Initialize bus sniffer
   - Execute test script (send commands to device)
   - Capture bus traffic during test execution
   - Stop capture and analyze:
     - AI anomaly detection (if trained)
     - Validation against script criteria
     - Timing constraint checks
   - Generate validation result with pass/fail and risk assessment.

## Extensibility Points

As noted in the README, the application is designed for extensibility:
- **New Bus Protocols**: Implement `IBusSniffer` in a new folder under `Hardware`.
- **Enhanced AI Models**: Extend or replace components in `FDAValidationApp.AI`.
- **New Device Types**: Create new test script implementations in `Core/CommandScript`.
- **UI Customization**: Modify views and view models in `FDAValidationApp.UI`.

## Common Development Tasks

### Adding a New Bus Protocol
1. Create a new folder under `src/FDAValidationApp.Hardware` (e.g., `USB`).
2. Implement the `IBusSniffer` interface (similar to `CanBusSniffer.cs` or `SerialPortSniffer.cs`).
3. Update `BusSnifferFactory` to recognize and instantiate the new sniffer.
4. Add any necessary NuGet packages to the hardware project's `.csproj`.

### Adding AI Capabilities
1. Modify or extend classes in `src/FDAValidationApp.AI`.
2. The `BusAnomalyDetector` is the primary extension point for new detection algorithms.
3. Training components can be added in the `Training` folder.

### Modifying the UI
1. Views are XAML files in `src/FDAValidationApp.UI/Views`.
2. Corresponding view models are in `src/FDAValidationApp.UI/ViewModels`.
3. Use Avalonia's data binding and commands to connect UI to view models.
4. Assets (images, icons) go in `src/FDAValidationApp.UI/Assets`.

### Creating a New Test Script
1. Implement the `ITestScript` interface in `src/FDAValidationApp.Core/CommandScript`.
2. Define the sequence of `ScriptStep` objects representing commands and expected responses.
3. Specify validation criteria via `GetValidationCriteria()`.
4. The demo application (`DemoTestScript`) provides a simple example.

## Notes for Claude Code

- The solution targets .NET 9.0, so ensure the SDK is installed.
- Avalonia UI requires platform-specific dependencies; refer to Avalonia documentation for development setup.
- When working with hardware-dependent code (bus sniffers), consider using demo implementations or mocks for testing without physical hardware.
- The solution builds successfully with `dotnet build` and runs as expected.
- Maintain the layered architecture: UI depends on Core, Hardware, and AI; Core is independent; Hardware and AI depend only on Core.