# Automata Suite

> **Regulatory Compliance**: This project adheres to **ISO/IEC 62304**, **ISO 13485**, **ISO 14971**, **21 CFR Part 820**, and **MISRA C#** guidelines for medical device software development.

## Overview

Automata is a multi-application system demonstrating inter-process communication (IPC) across three distinct .NET runtime environments. The architecture follows a **Distributed Desktop Composition** pattern with strict separation of concerns.

| Application | Framework | Purpose |
|:---|:---|:---|
| **Automata.Background** | .NET Framework 3.5 SP1 | Background calculator with system tray integration |
| **Automata.Foreground** | .NET Framework 4.0 | User interface for input/output |
| **Automata.Service** | .NET 8.0 | Windows Service orchestrating data flow |

## Architecture

```
┌─────────────────────────────────────────────────────────────────┐
│                        USER SESSION                             │
│  ┌───────────────────┐         ┌───────────────────┐           │
│  │ App 2: Foreground │◄───────►│ App 1: Background │           │
│  │   (WinForms UI)   │         │   (Tray Icon)     │           │
│  └────────┬──────────┘         └────────┬──────────┘           │
│           │ Named Pipe                  │ Named Pipe           │
│           │ (AutomataOrchestrator)      │ (AutomataCalculator) │
└───────────┼─────────────────────────────┼──────────────────────┘
            │                             │
┌───────────┼─────────────────────────────┼──────────────────────┐
│           │       SESSION 0 (SERVICE)   │                      │
│           ▼                             ▼                      │
│  ┌─────────────────────────────────────────────────┐           │
│  │            App 3: Windows Service               │           │
│  │  ┌─────────────────────────────────────────┐   │           │
│  │  │ Orchestrator                             │   │           │
│  │  │ • Receives input from App 2              │   │           │
│  │  │ • Calls AddNumber on App 1               │   │           │
│  │  │ • Logs result to Windows Event Log       │   │           │
│  │  │ • Sends result back to App 2             │   │           │
│  │  └─────────────────────────────────────────┘   │           │
│  └─────────────────────────────────────────────────┘           │
└─────────────────────────────────────────────────────────────────┘
```

## Prerequisites

- Windows 10/11 or Windows Server 2019+
- .NET Framework 3.5 SP1 (Windows Feature)
- .NET Framework 4.0
- .NET 8.0 SDK
- Administrator privileges (for Event Log source creation)

## Quick Start

### 1. Build the Solution
```powershell
dotnet build Automata.sln
```

### 2. Configure Registry (App 1)
```powershell
# Set the increment value (example: 5)
New-Item -Path "HKCU:\Software\Automata\App1" -Force
Set-ItemProperty -Path "HKCU:\Software\Automata\App1" -Name "ConfiguredValue" -Value 5 -Type DWord
```

### 3. Run the Applications
```powershell
# Terminal 1: Start App 1 (Background)
.\Automata.Background\bin\Debug\net35\Automata.Background.exe

# Terminal 2: Start App 3 (Service)
dotnet run --project Automata.Service

# Terminal 3: Start App 2 (Foreground)
.\Automata.Foreground\bin\Debug\net40\Automata.Foreground.exe
```

### 4. Test the Flow
1. Type an integer in App 2's input box (e.g., `10`)
2. Observe the output label update to `10 + ConfiguredValue` (e.g., `15`)
3. Check `App1.log` and Windows Event Viewer (`AutomataService` source)

## Project Structure

```
AutomataProject/
├── Automata.Background/       # .NET 3.5 Background App
│   ├── Core/
│   │   ├── Calculator.cs      # AddNumber logic
│   │   ├── IConfigProvider.cs # Abstraction for DI
│   │   ├── RegistryConfigProvider.cs
│   │   └── PipeHost.cs        # Named Pipe server
│   └── Form1.cs               # Tray icon wrapper
├── Automata.Foreground/       # .NET 4.0 UI App
│   ├── Core/
│   │   └── PipeClient.cs      # Named Pipe client
│   ├── Form1.cs               # UI logic
│   └── App.config             # Default input value
├── Automata.Service/          # .NET 8.0 Windows Service
│   ├── Orchestrator.cs        # IPC + Event Logging
│   ├── Worker.cs              # Service lifecycle
│   └── Program.cs             # Host configuration
├── Automata.Tests/            # Unit Tests (MSTest)
│   └── CalculatorTests.cs     # AddNumber verification
└── Documentation/             # Regulatory Documents
    ├── Software_Requirements_Specification.md
    ├── Software_Development_Plan.md
    ├── Verification_And_Validation_Report.md
    ├── Compliance_Traceability_Matrix.md
    └── Architecture_Modernization_Strategy.md
```

## Testing

```powershell
dotnet test Automata.Tests/Automata.Tests.csproj
```

Expected output:
```
Passed!  - Failed: 0, Passed: 3, Skipped: 0
```

## Regulatory Compliance

This project follows a structured software development lifecycle aligned with:

| Standard | Coverage |
|:---|:---|
| **ISO/IEC 62304** | Software lifecycle processes (Clauses 5.1-5.7) |
| **ISO 13485** | Quality Management System integration |
| **ISO 14971** | Risk Management (Hazard Analysis in SRS) |
| **21 CFR Part 820** | Design History File (DHF) elements |
| **MISRA C#** | Coding standard annotations in source |

See `Documentation/Compliance_Traceability_Matrix.md` for detailed mapping.

## License

This project is provided for assessment purposes only.

---

*Document Version: 1.0 | Last Updated: 2025-12-06*
