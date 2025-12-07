# Software Requirement Specification (SRS) & Implementation Plan

> [!IMPORTANT]
> **Regulatory Compliance Notice**: This project follows a rigorous development lifecycle aligned with **ISO/IEC 62304 (Medical Device Software)**, **ISO 13485 (QMS)**, and **MISRA C#** guidelines.
> - **Safety Class**: Class A (No direct harm, but strict reliability required).
> - **Architecture**: Modular, decoupled components with defined IPC interfaces.
> - **Traceability**: All requirements mapped to code and tests.

## 1. System Architecture

The system consists of three distinct components communicating via **Named Pipes** (Native Windows IPC), ensuring strictly local, low-latency, and secure data exchange without network overhead.

```mermaid
graph TD
    User((User)) -->|Input Integer| App2[App 2: Frontend UI]
    App2 -->|IPC: Push Value| App3[App 3: Windows Service]
    App3 -->|IPC: Request Add| App1[App 1: Background Tray App]
    App1 -->|Read Config| Reg[Windows Registry]
    App1 -->|Log Usage| FileLog[Log File]
    App1 -->|IPC: Return Result| App3
    App3 -->|Log Event| EventLog[Windows Event Log]
    App3 -->|IPC: Update Label| App2
    App2 -->|Display| User
```
![alt text](<Sys Architecture Diagram.png>)

### IPC Strategy (Inter-Process Communication)
- **Mechanism**: System.IO.Pipes.NamedPipeServerStream / NamedPipeClientStream.
- **Protocol**: BinaryWriter/Reader (Low overhead, typed) or Simple Text Protocol.
- **Security**: Access Control Lists (ACLs) applied to Pipe Security to allow Service (Session 0) <-> User Session communication.

## 2. Component Specifications

### App 1: Background Calculator (The "Device")
- **Framework**: .NET 3.5 SP1
- **Type**: Windows Forms (Hidden/Tray only) or Console with NotifyIcon.
- **Responsibility**: Perform calculation.
- **Requirements**:
  - `int addNumber(int arg)`: Core logic.
  - **Config**: Read `HKCU\Software\Automata\App1\ConfiguredValue`.
  - **Logging**: Append to `App1.log`.
  - **API**: Host Named Pipe `\\.\pipe\AutomataCalculator`.

### App 2: Foreground Interface (The "GUI")
- **Framework**: .NET 4.0 Client Profile
- **Type**: Windows Forms.
- **Responsibility**: User Input/Output.
- **Requirements**:
  - **Input**: specific TextBox restricted to Integers.
  - **Config**: `App.conf` for default input value.
  - **IPC**: Connect to `\\.\pipe\AutomataOrchestrator` (hosted by App3).
  - **Behavior**: On TextChange, send value to App3. Listen for updates from App3.

### App 3: Orchestrator Service (The "Controller")
- **Framework**: .NET 8.0
- **Type**: Windows Service (Worker).
- **Responsibility**: Coordinate data flow.
- **Requirements**:
  - **Host**: Named Pipe `\\.\pipe\AutomataOrchestrator`.
  - **Client**: Connect to `\\.\pipe\AutomataCalculator` (App1).
  - **Logic**:
    1. Receive new value from App2.
    2. Call App1 (`addNumber`).
    3. Log result to Windows Event Log (`Application` source `AutomataService`).
    4. Send result back to App2.

## 3. Regulatory & Quality Assurance Plan

### MISRA / Coding Standards
- **Explicit Types**: Use `int`, `string` instead of `var` where type is not obvious.
- **Error Handling**: No empty catch blocks. All IPC errors must be handled gracefully.
- **Validation**: All inputs (Registry, Config, User Input, IPC messages) must be validated before use.
- **Principled Concurrency**: Use `async/await` where possible (in .NET 8) and explicit Threading in legacy apps.

### Risk Management (ISO 14971)
- **Hazard Analysis**:
  - *Hazard*: Incorrect Input Data. -> *Control*: Type-safe IPC serialization in `Orchestrator.cs` and Input Validation in `Form1.cs` (App 2).
  - *Hazard*: Service Failure. -> *Control*: Event Logging in `Orchestrator.cs` and "Session 0" isolation.
  - *Hazard*: Unauthorized Access. -> *Control*: Pipe Security (ACLs) implemented in `PipeHost.cs` and `Orchestrator.cs`.
