# System Architecture Document (SAD)
**Version:** 1.0 (As-Built)  
**Standards:** IEC 62304 Architectural Design, ISO 14971, ISO 27001

---

# 1. System Context Overview

+------------------+ +--------------------+ +------------------------+
| Foreground App | <---> | Orchestrator Svc | <---> | Background Calculator |
| (PipeClient) | | (Orchestrator.cs) | | (Calculator.cs) |
+------------------+ +--------------------+ +------------------------+
↑ ↑
| |
| ShutdownManager |
+-------------shutdown------+


---

# 2. Software Decomposition (62304)

| Software Item | Modules | Source Files |
|--------------|----------|--------------|
| **SWI-1 Background App** | Calculator | `Calculator.cs` :contentReference[oaicite:8]{index=8} |
| **SWI-2 Foreground App** | PipeClient, ShutdownManager | `PipeClient.cs`, `ShutdownManager.cs` :contentReference[oaicite:9]{index=9} :contentReference[oaicite:10]{index=10} |
| **SWI-3 Service** | Orchestrator | `Orchestrator.cs` :contentReference[oaicite:11]{index=11} |

---

# 3. Inter-Process Communication Architecture

| Pipe Name | Direction | Purpose |
|-----------|-----------|---------|
| `AutomataOrchestrator` | SWI-2 ↔ SWI-3 | Exchange input/output |
| `AutomataCalculator` | SWI-3 → SWI-1 | Remote computation |
| `AutomataService` | SWI-2 → SWI-3 | Shutdown signal |
| `AutomataBackground` | SWI-2 → SWI-1 | Shutdown signal |

---

# 4. Runtime Behavior

## 4.1 Foreground App (SWI-2)
- Starts background communication loop  
- Auto-reconnect  
- Sends input changes  
- Updates UI via `OutputUpdated` event  

## 4.2 Orchestrator Service (SWI-3)
- Hosts server pipe  
- Listens for cmd `0`  
- Calls Background Calculator  
- Logs result  
- Returns output to Foreground  

## 4.3 Background App (SWI-1)
- Performs arithmetic  
- Logs to file  
- Responds to pipe requests  

---

# 5. Shutdown Architecture

1. Foreground triggers shutdown.  
2. Sends byte `255` to service (`AutomataService`).  
3. Service terminates.  
4. Foreground signals Background App.  
5. Fallback: terminate Background process.

---

# 6. Safety Architecture (14971 Mapping)

| Hazard | Control | Implementation Reference |
|--------|---------|--------------------------|
| Communication loss | Reconnect logic | `PipeClient.ConnectionLoop()` :contentReference[oaicite:12]{index=12} |
| Incorrect data | Command-byte protocol | All IPC code |
| Uncontrolled shutdown | Pipe-based shutdown | `ShutdownManager` |
| Missing audit trail | Event Log + File Log | `Calculator.cs`, `Orchestrator.cs` |

