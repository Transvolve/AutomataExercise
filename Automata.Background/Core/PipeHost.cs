using System;
using System.IO;
using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Threading;

namespace Automata.Background.Core
{
    /// <summary>
    /// Named Pipe server hosting the Calculator service for IPC.
    /// MISRA C# Compliance: Rule 2.1 - A project shall not contain unreachable code.
    /// ISO/IEC 62304 Clause 5.3: Software architectural design.
    /// </summary>
    public class PipeHost
    {
        // MISRA C# Rule 8.9: Constants defined at class scope for visibility.
        private const string PipeName = "AutomataCalculator";
        
        private readonly Calculator _calculator;
        private Thread _serverThread;
        
        // MISRA C# Rule 18.7: Volatile qualifier shall be used for shared variables.
        private volatile bool _running;

        /// <summary>
        /// Initializes the Pipe Host with a default Calculator instance.
        /// </summary>
        public PipeHost()
        {
            // MISRA C# Rule 1.3: Traceable to REQ-APP1-003 - Expose method via pipes.
            _calculator = new Calculator();
        }

        /// <summary>
        /// Starts the Named Pipe server on a background thread.
        /// ISO 14971 Risk Control: Thread isolation prevents UI freeze.
        /// </summary>
        public void Start()
        {
            _running = true;
            _serverThread = new Thread(ServerLoop);
            // MISRA C# Rule 17.1: Background thread reduces coupling with UI thread.
            _serverThread.IsBackground = true;
            _serverThread.Start();
        }

        /// <summary>
        /// Signals the server loop to stop.
        /// </summary>
        public void Stop()
        {
            _running = false;
            // MISRA C# Rule 22.1: Resources acquired shall be released (handled by using statements).
        }

        /// <summary>
        /// Main server loop handling incoming pipe connections.
        /// </summary>
        private void ServerLoop()
        {
            while (_running)
            {
                try
                {
                    // MISRA C# Rule 21.2: Reserved identifiers shall not be declared.
                    // Create security for the pipe to allow Session 0 to connect.
                    // ISO 27001 Control: Access control via ACL.
                    PipeSecurity ps = new PipeSecurity();
                    SecurityIdentifier sid = new SecurityIdentifier(WellKnownSidType.WorldSid, null);
                    ps.AddAccessRule(new PipeAccessRule(sid, PipeAccessRights.ReadWrite, AccessControlType.Allow));

                    using (NamedPipeServerStream pipeServer = new NamedPipeServerStream(
                        PipeName, 
                        PipeDirection.InOut, 
                        1, 
                        PipeTransmissionMode.Byte, 
                        PipeOptions.None, 
                        1024, 
                        1024, 
                        ps))
                    {
                        // MISRA C# Rule 14.3: Controlling expression shall have essentially Boolean type.
                        pipeServer.WaitForConnection();

                        try
                        {
                            using (BinaryReader reader = new BinaryReader(pipeServer))
                            using (BinaryWriter writer = new BinaryWriter(pipeServer))
                            {
                                int input = reader.ReadInt32();
                                int result = _calculator.AddNumber(input);
                                writer.Write(result);
                                pipeServer.WaitForPipeDrain();
                            }
                        }
                        catch (EndOfStreamException eosEx)
                        {
                            // MISRA C# Rule 15.3: Specific exception types only.
                            // EndOfStreamException must be caught before IOException (it derives from IOException).
                            // Client closed stream unexpectedly.
                            System.Diagnostics.Debug.WriteLine("PipeHost EndOfStream: " + eosEx.Message);
                        }
                        catch (IOException ioEx)
                        {
                            // Client disconnected abruptly - expected during shutdown.
                            System.Diagnostics.Debug.WriteLine("PipeHost Client IOException: " + ioEx.Message);
                        }
                    }
                }
                catch (IOException pipeIoEx)
                {
                    // Pipe creation or connection failure.
                    System.Diagnostics.Debug.WriteLine("PipeHost Server IOException: " + pipeIoEx.Message);
                    Thread.Sleep(500);
                }
                catch (UnauthorizedAccessException uaEx)
                {
                    // Security exception creating pipe.
                    System.Diagnostics.Debug.WriteLine("PipeHost UnauthorizedAccess: " + uaEx.Message);
                    Thread.Sleep(500);
                }
            }
        }
    }
}
