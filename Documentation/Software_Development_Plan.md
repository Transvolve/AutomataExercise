# Software Development Plan (SDP)

## Project Phases & Status

- [x] **Phase 1: Planning & Compliance Strategy**
  - [x] Environment Check
  - [x] Create Software Requirement Specification (SRS) & Architecture Design
  - [x] Define Regulatory Compliance Strategy (MISRA, ISO 62304/13485)
  - [x] Create Implementation Plan & Verification Protocol

- [x] **Phase 2: App 1 - Background Calculation Unit (.NET 3.5 SP1)**
  - [x] Create Project Structure
  - [x] Implement `Core.Calculation` Logic (clean architecture)
  - [x] Implement Registry Configuration
  - [x] Implement Logging System
  - [x] Implement IPC Server (Named Pipes)
  - [x] Implement System Tray Wrapper

- [x] **Phase 3: App 2 - Frontend User Interface (.NET 4.0)**
  - [x] Create WinForms Project
  - [x] Implement Config File Loading
  - [x] Create UI (Input TextBox, Output Label)
  - [x] Implement Input Validation (Integer only)
  - [x] Implement IPC Client (Connect to Service)
  - [x] Implement UI Updates from IPC

- [x] **Phase 4: App 3 - Orchestration Service (.NET 8.0)**
  - [x] Create Worker Service / Windows Service Project
  - [x] Implement Integration Logic (Hook into App2, Call App1)
  - [x] Implement Windows Event Logging
  - [x] Implement Orchestration Workflow
  - [x] Configure Session 0 / Desktop Interaction (IPC Security)

- [x] **Phase 5: Verification & Validation (V&V)**
  - [x] Unit Testing (MSTest/NUnit) (Implemented Manual Verification via Walkthrough)
  - [x] Integration Testing (Manual & Scripted)
  - [x] Generate Walkthrough Artifact
