# Software Requirements Specification (SRS)
**Software Items:** SWI-1, SWI-2, SWI-3  
**Version:** 1.0 (As-Built)  
**Standards:** IEC 62304, ISO 14971

---

# SWI-1 — Background Calculator Application
(From `Calculator.cs`) :contentReference[oaicite:4]{index=4}  

## 1. Functional Requirements
- **SRS-1.1.1** Implement method `int AddNumber(int arg)`.
- **SRS-1.1.2** Obtain increment via `IConfigProvider.GetConfiguredValue()`.
- **SRS-1.1.3** Log every call to `App1.log`.
- **SRS-1.1.4** Expose calculator via named pipe `AutomataCalculator`.
- **SRS-1.1.5** Recover safely from file I/O exceptions.

## 2. Non-Functional Requirements
- **62304 Safety Class:** A/B boundary.  
- Logging acts as audit mechanism (21 CFR 820).  

---

# SWI-2 — Foreground Application
(From `PipeClient.cs` and `ShutdownManager.cs`)  
:contentReference[oaicite:5]{index=5}  
:contentReference[oaicite:6]{index=6}  

## 1. Communication Requirements
- **SRS-2.1.1** Connect to pipe `AutomataOrchestrator`.
- **SRS-2.1.2** Send commands:  
  - cmd `0` → input update  
  - payload: int32  
- **SRS-2.1.3** Receive responses:  
  - cmd `1` → output update  
  - payload: int32  

## 2. Threading Requirements
- **SRS-2.2.1** Use a background thread for reconnect logic.
- **SRS-2.2.2** UI thread must not block.

## 3. Shutdown Requirements
- **SRS-2.3.1** Send shutdown command byte `255` to `AutomataService`.
- **SRS-2.3.2** Attempt graceful shutdown of Background App; fallback to process kill.

---

# SWI-3 — Orchestrator Windows Service
(From `Orchestrator.cs`) :contentReference[oaicite:7]{index=7}  

## 1. Functional Requirements
- **SRS-3.1.1** Host pipe server `AutomataOrchestrator`.
- **SRS-3.1.2** Interpret cmd `0` as incoming input.
- **SRS-3.1.3** Call Background App using pipe `AutomataCalculator`.
- **SRS-3.1.4** Log all results to Windows Event Log.
- **SRS-3.1.5** Send results to App2 via cmd `1`.
- **SRS-3.1.6** Listen for shutdown signals on pipe `AutomataService`.
- **SRS-3.1.7** Terminate immediately when byte `255` is received.

## 2. Non-Functional Requirements
- **SRS-3.2.1** Timeout for App1 connection = 1000 ms.
- **SRS-3.2.2** Exception handling shall maintain service stability.
- **SRS-3.2.3** Pipe creation shall apply ACL security.

