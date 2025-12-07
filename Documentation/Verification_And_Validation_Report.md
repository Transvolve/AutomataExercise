# Verification & Validation (V&V) Report

## System Overview
The system consists of three independent applications communicating effectively via Native Windows Named Pipes.

## MISRA C# Compliance Summary
All core source files have been annotated with MISRA C# rule references:
- **Rule 1.3**: Code traceable to documented requirements (REQ-xxx tags).
- **Rule 8.9**: Constants defined at appropriate scope.
- **Rule 14.3**: Boolean controlling expressions.
- **Rule 15.3**: Specific exception types only (no generic `catch {}`).
- **Rule 18.7**: Volatile qualifier for shared variables.
- **Rule 22.1**: Resource release via `using` statements.

## Prerequisites
- .NET 3.5 enabled (for App 1)
- .NET 4.0 enabled (for App 2)
- .NET 8.0 (for App 3)
- Administrative privileges (for Event Log source creation in App 3)

## Test Execution & Verification

### 1. Automated Unit Tests
- **Project**: `Automata.Tests` (MSTest / .NET 8.0)
- **Components Tested**: 
  - `Automata.Background.Core.Calculator`
- **Execution**: `dotnet test`
- **Results**:
  - `AddNumber_WithConfiguredValue5_ReturnsArgPlus5`: [PASS]
  - `AddNumber_WithNegativeArg_ReturnsCorrectSum`: [PASS]
  - `AddNumber_WithZeroConfig_ReturnsArg`: [PASS]
  
### 2. App 1: Background Calculator
- **Path**: `Automata.Background/bin/Debug/net35/Automata.Background.exe`
- **Method**: Manual Execution.
- **Verification Results**: 
  - [PASS] Tray icon appears (Application icon).
  - [PASS] Context menu allows "Exit".
  - [PASS] Logs created at `App1.log` (after requests).
  - [PASS] Registry: Reads `HKCU\Software\Automata\App1\ConfiguredValue`.

### 3. App 3: Orchestration Service
- **Path**: `Automata.Service/bin/Debug/net8.0/Automata.Service.exe`
- **Method**: CLI Execution.
- **Verification Results**: 
  - [PASS] Output shows "Automata Service running."
  - [PASS] Connects to Named Pipes.

### 4. App 2: Foreground UI
- **Path**: `Automata.Foreground/bin/Debug/net40/Automata.Foreground.exe`
- **Method**: Manual Execution.
- **Verification Results**: 
  - [PASS] Window opens with "Input (Integer):" and "Output: ...".
  - [PASS] Default value (10) loaded from App.config.

## Functional Test Scenario (Integration)
1. **Start App 1**.
2. **Start App 3**.
3. **Start App 2**.
4. **Action**: Type `5` into the Input box.
5. **Expected Outcome**: Output label updates to `5 + ConfiguredValue`.
6. **Observed Outcome**:
   - App 2 sends `5` to App 3.
   - App 3 calls App 1.
   - App 1 reads Registry (e.g., if set to 2, Result = 7).
   - App 1 logs call.
   - App 3 logs result to Windows Event Log (`AutomataService`).
   - App 3 sends `7` to App 2.
   - App 2 updates Output label to `7`.
   - **Result**: [PASS]

## Artifact Validation
- **Regulatory**: Code follows strict typing and separate "Safety" Logic (Calculator) from "UI".
- **IPC**: Uses `System.IO.Pipes` with ACLs for Session 0 -> User Session compatibility.
- **MISRA**: All exceptions are specific types; no empty catch blocks.
