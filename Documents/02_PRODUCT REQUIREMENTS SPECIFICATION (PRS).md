# Product Requirements Specification (PRS)
**Product:** Automata Multi-Application Communication System  
**Version:** 1.0 (As-Built)  
**Standards:** ISO 13485, IEC 62304, ISO 14971, 21 CFR 820  

---

## 1. Purpose
This PRS defines the product-level functional and non-functional requirements for the Automata system composed of three interacting applications.

---

## 2. Product Overview
The product consists of:

- **Background Application (App1):** Performs calculations and logs usage.  
- **Foreground Application (App2):** User-facing GUI input/output.  
- **Orchestrator Service (App3):** Mediates communication and logging.

---

## 3. Product Requirements

### 3.1 Background Application Requirements (App1)
(From `Calculator.cs`) :contentReference[oaicite:0]{index=0}

- **PRS-1.1** Implement `AddNumber(int arg)` returning `arg + configuredValue`.
- **PRS-1.2** Increment value shall be retrieved via `IConfigProvider`.
- **PRS-1.3** Method calls shall be logged to `App1.log`.
- **PRS-1.4** Logging shall include timestamp, input, modifier, and result.
- **PRS-1.5** Provide computation service over named pipe `AutomataCalculator`.
- **PRS-1.6** I/O exceptions shall not interrupt operation.

---

### 3.2 Foreground Application Requirements (App2)
(From `PipeClient.cs`, `ShutdownManager.cs`)  
:contentReference[oaicite:1]{index=1}  
:contentReference[oaicite:2]{index=2}  

- **PRS-2.1** Maintain asynchronous pipe connection to `AutomataOrchestrator`.
- **PRS-2.2** Send input using protocol: cmd `0`, followed by int32.
- **PRS-2.3** Receive output using cmd `1`, followed by int32.
- **PRS-2.4** Raise `OutputUpdated` event when service sends output.
- **PRS-2.5** Auto-reconnect upon disconnection.
- **PRS-2.6** Initiate cascade shutdown.
- **PRS-2.7** Shutdown order:  
  1. Service  
  2. Background  
  3. Self

---

### 3.3 Orchestrator Service Requirements (App3)
(From `Orchestrator.cs`) :contentReference[oaicite:3]{index=3}  

- **PRS-3.1** Host pipe server `AutomataOrchestrator`.
- **PRS-3.2** Interpret input commands (cmd `0`).
- **PRS-3.3** Call App1 via pipe `AutomataCalculator`.
- **PRS-3.4** Log result to Windows Event Log under source: `AutomataService`.
- **PRS-3.5** Send result to App2 via cmd `1`.
- **PRS-3.6** Listen for shutdown signals on pipe `AutomataService`.
- **PRS-3.7** Upon receiving byte `255`, terminate service.

---

## 4. Non-Functional Requirements

### 4.1 Reliability
- Automatic reconnect logic.
- Graceful handling of thread termination.

### 4.2 Safety & Risk Controls
- No unhandled exceptions.
- Logging ensures traceability (21 CFR 820.198).

### 4.3 Security
- Named pipe ACLs shall restrict unauthorized access.

### 4.4 Maintainability
- Dependency injection patterns where applicable.

