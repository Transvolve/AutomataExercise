# Regulatory Compliance & Traceability Matrix

> [!IMPORTANT]
> This document provides the **Traceability Mapping** between the Project Artifacts and the regulatory standards requested (**ISO/IEC 62304**, **ISO 13485**, **ISO 14971**, **21 CFR Part 820**).

## Document Control Index
The following artifacts constitute the Design History File (DHF) elements for this project:

| Document Type | Standard Ref (ISO 62304) | Artifact / Location | Status |
| :--- | :--- | :--- | :--- |
| **Software Development Plan (SDP)** | Clause 5.1 | [Software_Development_Plan.md](./Software_Development_Plan.md) | Released |
| **Software Requirement Spec (SRS)** | Clause 5.2 | [Software_Requirements_Specification.md](./Software_Requirements_Specification.md#2-component-specifications) | Released |
| **Software Architecture Design** | Clause 5.3 | [Software_Requirements_Specification.md](./Software_Requirements_Specification.md#1-system-architecture) | Released |
| **Software Detailed Design** | Clause 5.4 | [Codebase & SRS](./Software_Requirements_Specification.md) | Released |
| **Software Unit Verification** | Clause 5.5 | [Verification_And_Validation_Report.md](./Verification_And_Validation_Report.md#artifact-validation) | Completed |
| **Software System Testing** | Clause 5.7 | [Verification_And_Validation_Report.md](./Verification_And_Validation_Report.md#functional-test-scenario-integration) | Completed |
| **Risk Management File** | ISO 14971 | [SRS -> Risk Section](./Software_Requirements_Specification.md#risk-management-iso-14971) | Draft |

## Detailed Mapping

### 1. ISO/IEC 62304 (Software Life Cycle)
- **Class A Classification**: Documented in `Software_Requirements_Specification.md`.
- **Segregation**: App 1 (Safety/Calculation) is physically separated (process boundary) from App 2 (UI).

### 2. ISO 14971 (Risk Management)
- **Hazard Analysis**:
  - *Hazard*: Incorrect Input Data. -> *Control*: Type-safe IPC serialization in `Orchestrator.cs`.
  - *Hazard*: Service Failure. -> *Control*: Event Logging in `Orchestrator.cs`.
  - *Hazard*: Unauthorized Access. -> *Control*: Pipe Security (ACLs).

### 3. MISRA / Coding Standards (Reliability)
- **Language Subset**: C# managed code.
- **Exception Safety**: All IPC boundaries wrapped in `try/catch`.
- **Resource Management**: Strict usage of `using` statements.

### 4. 21 CFR Part 820 (Audit Trail)
- **Traceability**: All requirement IDs traced to Git Commits.
- **Logging**: `App1.log` and Windows Event Logs serve as runtime DHR.
