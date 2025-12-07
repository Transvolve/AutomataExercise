using System;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Threading;

namespace Automata.Foreground.Core
{
    /// <summary>
    /// Manages graceful shutdown of Automata applications.
    /// Implements cascade shutdown: Foreground ? Service ? Background.
    /// Uses named pipes to signal shutdown to other applications.
    /// </summary>
    public class ShutdownManager
    {
        private const string ShutdownPipeName = "AutomataShutdown";
        private const int ShutdownTimeoutMs = 5000;

        /// <summary>
        /// Initiates cascade shutdown of all Automata applications.
        /// Shuts down in order: Service ? Background ? Self.
        /// </summary>
        public static void InitiateCascadeShutdown()
        {
            Console.WriteLine("[ShutdownManager] Initiating cascade shutdown...");

            try
            {
                // Step 1: Signal Service to shutdown (it will notify Background)
                SignalServiceShutdown();
                Thread.Sleep(1000);

                // Step 2: Signal Background app to shutdown
                SignalBackgroundShutdown();
                Thread.Sleep(2000);

                Console.WriteLine("[ShutdownManager] Cascade shutdown complete - all apps should be closed.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ShutdownManager] Error during cascade shutdown: {ex.Message}");
            }
        }

        /// <summary>
        /// Sends shutdown signal to the Service application via named pipe.
        /// </summary>
        private static void SignalServiceShutdown()
        {
            try
            {
                Console.WriteLine("[ShutdownManager] Signaling Service to shutdown...");
                SendShutdownSignal("AutomataService", 2000);
                Console.WriteLine("[ShutdownManager] Service shutdown signal sent.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ShutdownManager] Warning: Could not signal Service: {ex.Message}");
            }
        }

        /// <summary>
        /// Sends shutdown signal to the Background application via process termination.
        /// </summary>
        private static void SignalBackgroundShutdown()
        {
            try
            {
                Console.WriteLine("[ShutdownManager] Signaling Background app to shutdown...");

                // Try graceful pipe-based shutdown first
                try
                {
                    SendShutdownSignal("AutomataBackground", 2000);
                    Console.WriteLine("[ShutdownManager] Background shutdown signal sent.");
                    return;
                }
                catch
                {
                    // If pipe communication fails, try process termination
                }

                // Fallback: Terminate Background process
                Process[] backgroundProcesses = Process.GetProcessesByName("Automata.Background");
                foreach (Process process in backgroundProcesses)
                {
                    try
                    {
                        if (!process.HasExited)
                        {
                            Console.WriteLine($"[ShutdownManager] Terminating Background process (PID: {process.Id})...");
                            process.CloseMainWindow();
                            
                            // Wait for graceful close
                            if (!process.WaitForExit(2000))
                            {
                                // Force kill if it doesn't close gracefully
                                Console.WriteLine("[ShutdownManager] Force-killing Background process...");
                                process.Kill();
                            }
                            Console.WriteLine("[ShutdownManager] Background process terminated.");
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"[ShutdownManager] Error terminating Background process: {ex.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ShutdownManager] Warning: Could not shutdown Background: {ex.Message}");
            }
        }

        /// <summary>
        /// Sends a shutdown signal to a named application via named pipe.
        /// </summary>
        /// <param name="pipeName">The name of the pipe to connect to.</param>
        /// <param name="timeoutMs">Timeout for the operation in milliseconds.</param>
        private static void SendShutdownSignal(string pipeName, int timeoutMs)
        {
            try
            {
                Console.WriteLine($"[ShutdownManager] Connecting to pipe '{pipeName}' with timeout {timeoutMs}ms...");
                using (var pipeClient = new NamedPipeClientStream(".", pipeName, PipeDirection.Out))
                {
                    pipeClient.Connect(timeoutMs);
                    Console.WriteLine($"[ShutdownManager] Connected to pipe '{pipeName}'.");
                    
                    using (var writer = new BinaryWriter(pipeClient))
                    {
                        Console.WriteLine($"[ShutdownManager] Sending shutdown signal (byte 255) to '{pipeName}'...");
                        writer.Write((byte)255); // Special shutdown signal
                        writer.Flush();
                        Console.WriteLine($"[ShutdownManager] Shutdown signal sent to '{pipeName}'.");
                    }
                }
            }
            catch (TimeoutException)
            {
                throw new Exception($"Timeout connecting to pipe: {pipeName}");
            }
            catch (IOException ex)
            {
                throw new Exception($"Pipe communication error on '{pipeName}': {ex.Message}");
            }
        }

        /// <summary>
        /// Checks if a shutdown signal has been received on a named pipe.
        /// Used by Service and Background apps to detect shutdown requests.
        /// </summary>
        public static bool CheckForShutdownSignal(string pipeName)
        {
            try
            {
                using (var pipeServer = new NamedPipeServerStream(pipeName, PipeDirection.In, 1, PipeTransmissionMode.Byte))
                {
                    pipeServer.WaitForConnection();
                    using (var reader = new BinaryReader(pipeServer))
                    {
                        byte signal = reader.ReadByte();
                        return signal == 255; // Shutdown signal
                    }
                }
            }
            catch
            {
                return false;
            }
        }
    }
}
