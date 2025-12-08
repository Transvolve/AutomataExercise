# Traceability Matrix  
**Version:** 1.0 (As-Built)  
**Scope:** URS → PRS → SRS → Code → Tests  

---

## Legend  
- URS = User Requirement  
- PRS = Product Requirement  
- SRS = Software Requirement  
- CODE = Implementation Location  
- TEST = Verification Test

---

# 1. Traceability Table

| URS ID | PRS ID | SRS ID | Code Reference | Test Case |
|--------|--------|--------|----------------|-----------|

| **URS-1** Background app performs configurable arithmetic | PRS-1.1, PRS-1.2 | SRS-1.1.1, SRS-1.1.2 | `Calculator.cs` (AddNumber, ctor) :contentReference[oaicite:13]{index=13} | TEST-APP1-001 Verify addition with config |
| **URS-2** Background app logs operations | PRS-1.3, PRS-1.4 | SRS-1.1.3 | `Calculator.cs` (LogCall) :contentReference[oaicite:14]{index=14} | TEST-APP1-002 Validate log contents |
| **URS-3** Apps communicate through native IPC | PRS-1.5, PRS-2.1, PRS-3.1 | SRS-1.1.4, SRS-2.1.*, SRS-3.1.1 | Named pipes in all code files | TEST-IPC-001 Pipe connectivity |
| **URS-4** Foreground app accepts input, receives output | PRS-2.2–2.4 | SRS-2.1.* | `PipeClient.cs` (SendInput, OutputUpdated) :contentReference[oaicite:15]{index=15} | TEST-APP2-001 UI + pipe integration |
| **URS-5** Windows service orchestrates calculation | PRS-3.2–3.5 | SRS-3.1.* | `Orchestrator.cs` ServerLoop, CallCalculator :contentReference[oaicite:16]{index=16} | TEST-APP3-001 Full round-trip calculation |
| **URS-6** System supports safe shutdown | PRS-2.6–2.7, PRS-3.6–3.7 | SRS-2.3.*, SRS-3.1.6 | `ShutdownManager.cs`, shutdown pipe logic :contentReference[oaicite:17]{index=17} | TEST-SHUT-001 Shutdown cascade |

---

# 2. Coverage Summary

- **100% of URS mapped to PRS, SRS, and Code**  
- Tests defined for every requirement category  
- Compliant with IEC 62304 traceability expectations

