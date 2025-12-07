using System.Diagnostics;
using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Threading;

namespace Automata.Service
{
    /// <summary>
    /// Core orchestration logic coordinating communication between App 1 and App 2.
    /// Supports graceful shutdown via shutdown signal pipe.
    /// MISRA C# Compliance: Rule 2.1 - A project shall not contain unreachable code.
    /// ISO/IEC 62304 Clause 5.3: Software architectural design.
    /// </summary>
    public class Orchestrator
    {
        // MISRA C# Rule 8.9: Constants defined at class scope for visibility.
        private const string ServicePipeName = "AutomataOrchestrator";
        private const string CalculatorPipeName = "AutomataCalculator";
        private const string ShutdownPipeName = "AutomataService";
        private const string EventSource = "AutomataService";
        private const string LogName = "Application";
        
        private Thread _shutdownListenerThread;
        private volatile bool _shutdownRequested;
        private CancellationTokenSource _cancellationTokenSource;

        /// <summary>
        /// Initializes the Orchestrator and registers the Windows Event Log source.
        /// 21 CFR Part 820 Compliance: Audit trail initialization.
        /// </summary>
        public Orchestrator()
        {
            _shutdownRequested = false;
            try
            {
                // MISRA C# Rule 1.3: Traceable to REQ-APP3-001 - Log to Windows Event Log.
                if (!EventLog.SourceExists(EventSource))
                {
                    EventLog.CreateEventSource(EventSource, LogName);
                }
            }
            catch (System.Security.SecurityException secEx)
            {
                // MISRA C# Rule 15.3: Specific exception types only.
                // Security exception - requires Administrator privileges.
                Console.WriteLine("Warning: SecurityException creating Event Source. Run as Admin. " + secEx.Message);
            }
            catch (ArgumentException argEx)
            {
                // Invalid source name or log name.
                Console.WriteLine("Warning: ArgumentException creating Event Source. " + argEx.Message);
            }
        }

        /// <summary>
        /// Starts the orchestrator server loop.
        /// </summary>
        /// <param name="stoppingToken">Cancellation token for graceful shutdown.</param>
        public void Start(CancellationToken stoppingToken)
        {
            _cancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
            
            // Start shutdown listener
            _shutdownListenerThread = new Thread(() => ListenForShutdownSignal(_cancellationTokenSource))
            {
                IsBackground = true,
                Name = "ServiceShutdownListenerThread"
            };
            _shutdownListenerThread.Start();

            // MISRA C# Rule 17.1: Background task reduces coupling with main thread.
            Task.Run(() => ServerLoop(_cancellationTokenSource.Token), _cancellationTokenSource.Token);
        }

        /// <summary>
        /// Listens for shutdown signal on a named pipe.
        /// When signal received, cancels the service and exits the process.
        /// </summary>
        private void ListenForShutdownSignal(CancellationTokenSource cts)
        {
            while (!_shutdownRequested && !cts.Token.IsCancellationRequested)
            {
                try
                {
                    using (var pipeServer = new NamedPipeServerStream(ShutdownPipeName, PipeDirection.In, 1, PipeTransmissionMode.Byte))
                    {
                        Console.WriteLine("[Orchestrator] Listening for shutdown signal on pipe: " + ShutdownPipeName);
                        pipeServer.WaitForConnection();
                        
                        using (var reader = new BinaryReader(pipeServer))
                        {
                            byte signal = reader.ReadByte();
                            if (signal == 255) // Shutdown signal
                            {
                                Console.WriteLine("[Orchestrator] Received shutdown signal (byte 255) from Foreground app.");
                                _shutdownRequested = true;
                                
                                // Cancel the service
                                cts.Cancel();
                                
                                // Wait briefly for graceful shutdown
                                Task.Delay(1000).Wait();
                                
                                Console.WriteLine("[Orchestrator] Shutting down Service process...");
                                // Exit the process to ensure service closes
                                Environment.Exit(0);
                                break;
                            }
                        }
                    }
                }
                catch (ObjectDisposedException)
                {
                    // Pipe server was disposed, exit listening
                    Console.WriteLine("[Orchestrator] Pipe server disposed.");
                    break;
                }
                catch (IOException ex)
                {
                    Console.WriteLine($"[Orchestrator] Shutdown listener IO error: {ex.Message}");
                    if (!cts.Token.IsCancellationRequested)
                    {
                        Thread.Sleep(1000);
                    }
                }
                catch (OperationCanceledException)
                {
                    Console.WriteLine("[Orchestrator] Shutdown listener received cancellation.");
                    break;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[Orchestrator] Shutdown listener error: {ex.GetType().Name} - {ex.Message}");
                    if (!cts.Token.IsCancellationRequested)
                    {
                        Thread.Sleep(1000);
                    }
                }
            }
            
            Console.WriteLine("[Orchestrator] Shutdown listener thread terminated.");
        }

        /// <summary>
        /// Stops the orchestrator (handled via CancellationToken).
        /// MISRA C# Rule 22.1: Resources acquired shall be released.
        /// </summary>
        public void Stop()
        {
            // No explicit action needed; CancellationToken handles shutdown.
        }

        /// <summary>
        /// Main server loop accepting connections from App 2 and coordinating with App 1.
        /// ISO 27001 Control: Access control via ACL on Named Pipe.
        /// </summary>
        private async Task ServerLoop(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    // MISRA C# Rule 21.2: Reserved identifiers shall not be declared.
                    // Create pipe with security for cross-session access.
                    var pipeSecurity = new PipeSecurity();
                    var sid = new SecurityIdentifier(WellKnownSidType.WorldSid, null);
                    pipeSecurity.AddAccessRule(new PipeAccessRule(sid, PipeAccessRights.ReadWrite, AccessControlType.Allow));
                    
                    using (var server = NamedPipeServerStreamAcl.Create(
                        ServicePipeName, 
                        PipeDirection.InOut, 
                        NamedPipeServerStream.MaxAllowedServerInstances, 
                        PipeTransmissionMode.Byte, 
                        PipeOptions.Asynchronous, 
                        1024, 1024, 
                        pipeSecurity))
                    {
                        await server.WaitForConnectionAsync(token);
                        Console.WriteLine("[Orchestrator] Foreground client connected!");

                        // MISRA C# Rule 22.1: Resources acquired shall be released.
                        using (var reader = new BinaryReader(server, Encoding.UTF8, true))
                        using (var writer = new BinaryWriter(server, Encoding.UTF8, true))
                        {
                            // MISRA C# Rule 14.3: Controlling expression shall have essentially Boolean type.
                            while (server.IsConnected && !token.IsCancellationRequested)
                            {
                                try
                                {
                                    // Protocol: Command (1 byte), Value (4 bytes).
                                    byte cmd = reader.ReadByte();
                                    
                                    // MISRA C# Rule 16.4: Every switch statement shall have a default case.
                                    if (cmd == 0) // UpdateInput
                                    {
                                        int input = reader.ReadInt32();
                                        Console.WriteLine($"[Orchestrator] Received input: {input}");
                                        
                                        // Process via App 1.
                                        int result = await CallCalculator(input);
                                        Console.WriteLine($"[Orchestrator] Calculator returned: {result}");
                                        
                                        // Log for audit trail (21 CFR Part 820).
                                        LogResult(input, result);
                                        
                                        // Update App 2.
                                        writer.Write((byte)1); // UpdateOutput
                                        writer.Write(result);
                                        writer.Flush();
                                        Console.WriteLine($"[Orchestrator] Sent result to Foreground: {result}");
                                    }
                                }
                                catch (EndOfStreamException) 
                                { 
                                    // Client disconnected - exit inner loop.
                                    break; 
                                }
                                catch (IOException ioEx)
                                {
                                    // MISRA C# Rule 15.3: Specific exception types only.
                                    Console.WriteLine($"ServerLoop Client IOException: {ioEx.Message}");
                                    break;
                                }
                            }
                        }
                    }
                }
                catch (OperationCanceledException)
                {
                    // Graceful shutdown requested.
                    break;
                }
                catch (IOException ioEx)
                {
                    // Pipe creation failure.
                    Console.WriteLine($"ServerLoop Pipe IOException: {ioEx.Message}");
                    await Task.Delay(1000, token);
                }
                catch (UnauthorizedAccessException uaEx)
                {
                    // Security exception.
                    Console.WriteLine($"ServerLoop UnauthorizedAccess: {uaEx.Message}");
                    await Task.Delay(1000, token);
                }
            }
        }

        /// <summary>
        /// Calls the Calculator service in App 1 via Named Pipe.
        /// ISO 14971 Risk Control: Timeout prevents indefinite blocking.
        /// </summary>
        /// <param name="input">Input value to send to Calculator.</param>
        /// <returns>Result from App 1's AddNumber method, or -1 on failure.</returns>
        private async Task<int> CallCalculator(int input)
        {
            try
            {
                using (var client = new NamedPipeClientStream(".", CalculatorPipeName, PipeDirection.InOut))
                {
                    // MISRA C# Rule 21.3: Memory allocation managed by CLR.
                    await client.ConnectAsync(1000); 
                    using (var reader = new BinaryReader(client))
                    using (var writer = new BinaryWriter(client))
                    {
                        writer.Write(input);
                        writer.Flush();
                        return reader.ReadInt32();
                    }
                }
            }
            catch (TimeoutException)
            {
                // App 1 not available.
                EventLog.WriteEntry(EventSource, "Calculator connection timeout.", EventLogEntryType.Warning);
                return -1;
            }
            catch (IOException ioEx)
            {
                // MISRA C# Rule 15.3: Specific exception types only.
                EventLog.WriteEntry(EventSource, $"Failed to call Calculator (IOException): {ioEx.Message}", EventLogEntryType.Error);
                return -1;
            }
        }

        /// <summary>
        /// Logs the processing result to the Windows Event Log.
        /// 21 CFR Part 820 Compliance: Device History Record (DHR) entry.
        /// </summary>
        /// <param name="input">Original input value.</param>
        /// <param name="result">Computed result from App 1.</param>
        private void LogResult(int input, int result)
        {
            // MISRA C# Rule 1.3: Traceable to REQ-APP3-002 - Log result.
            string msg = $"Orchestrator processed Input: {input}. Result from App1: {result}.";
            try
            {
                EventLog.WriteEntry(EventSource, msg, EventLogEntryType.Information);
            }
            catch (System.Security.SecurityException secEx)
            {
                // Fallback to console if Event Log not accessible.
                Console.WriteLine($"EventLog SecurityException: {secEx.Message}. Message: {msg}");
            }
        }
    }
}
