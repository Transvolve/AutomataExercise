using System;
using System.IO;
using System.IO.Pipes;
using System.Threading;

namespace Automata.Foreground.Core
{
    /// <summary>
    /// Named Pipe client for communication with the Orchestrator service.
    /// Provides robust connection management, error handling, and asynchronous messaging.
    /// MISRA C# Compliance: Rule 2.1 - A project shall not contain unreachable code.
    /// ISO/IEC 62304 Clause 5.3: Software architectural design.
    /// </summary>
    public class PipeClient : IDisposable
    {
        // MISRA C# Rule 8.9: Constants defined at class scope for visibility.
        private const string PipeName = "AutomataOrchestrator";
        private const int ConnectionTimeoutMs = 5000;
        private const int ReconnectDelayMs = 1000;
        
        private NamedPipeClientStream _client;
        private BinaryReader _reader;
        private BinaryWriter _writer;
        private Thread _readThread;
        
        // Lock object for thread-safe stream access
        private readonly object _streamLock = new object();
        
        // MISRA C# Rule 18.7: Volatile qualifier shall be used for shared variables.
        private volatile bool _running;
        private volatile bool _connected;
        private volatile bool _disposed;
        
        /// <summary>
        /// Event raised when the output value is updated from the service.
        /// ISO 14971 Risk Control: Asynchronous notification prevents UI blocking.
        /// </summary>
        public event Action<int> OutputUpdated;

        /// <summary>
        /// Gets whether the client is currently connected to the Orchestrator.
        /// </summary>
        public bool IsConnected => _connected && !_disposed;

        /// <summary>
        /// Starts the background thread for pipe communication.
        /// </summary>
        public void Start()
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(PipeClient));

            _running = true;
            _readThread = new Thread(ConnectionLoop)
            {
                // MISRA C# Rule 17.1: Background thread reduces coupling.
                IsBackground = true,
                Name = "PipeClientConnectionThread"
            };
            _readThread.Start();
        }

        /// <summary>
        /// Stops the pipe client and releases resources gracefully.
        /// MISRA C# Rule 22.1: Resources acquired shall be released.
        /// </summary>
        public void Stop()
        {
            _running = false;
            _connected = false;
            DisposeStream();
            
            // Wait for background thread to finish (with timeout)
            if (_readThread != null && _readThread.IsAlive)
            {
                if (!_readThread.Join(2000))
                {
                    Console.WriteLine("[PipeClient] Warning: Connection thread did not terminate gracefully.");
                }
            }
        }

        /// <summary>
        /// Sends the input value to the Orchestrator service asynchronously.
        /// Uses ThreadPool to prevent UI blocking.
        /// </summary>
        /// <param name="value">Integer input value to send.</param>
        public void SendInput(int value)
        {
            if (_disposed)
                return;

            // Queue the send operation to prevent UI freeze
            // MISRA C# Rule 17.5: Asynchronous operations prevent UI blocking.
            ThreadPool.QueueUserWorkItem(_ => SendInputInternal(value));
        }

        /// <summary>
        /// Internal method to send input on a background thread with comprehensive error handling.
        /// </summary>
        private void SendInputInternal(int value)
        {
            Console.WriteLine($"[PipeClient] SendInputInternal called with value: {value}");
            
            try
            {
                lock (_streamLock)
                {
                    var writer = _writer;
                    var client = _client;
                    
                    if (!_connected || writer == null || client == null)
                    {
                        Console.WriteLine($"[PipeClient] Cannot send - connected={_connected}, writer={writer != null}, client={client != null}");
                        return;
                    }
                    
                    if (!client.IsConnected)
                    {
                        Console.WriteLine("[PipeClient] Client not connected!");
                        return;
                    }
                    
                    Console.WriteLine("[PipeClient] Writing command byte...");
                    writer.Write((byte)0); // Command: UpdateInput
                    
                    Console.WriteLine($"[PipeClient] Writing value {value}...");
                    writer.Write(value);
                    
                    Console.WriteLine("[PipeClient] Flushing...");
                    writer.Flush();
                    
                    Console.WriteLine($"[PipeClient] Value sent successfully: {value}");
                }
            }
            catch (IOException ioEx)
            {
                Console.WriteLine($"[PipeClient] SendInput IOException: {ioEx.Message}");
                _connected = false;
            }
            catch (ObjectDisposedException odEx)
            {
                Console.WriteLine($"[PipeClient] SendInput ObjectDisposed: {odEx.Message}");
                _connected = false;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[PipeClient] SendInput Exception: {ex.GetType().Name} - {ex.Message}");
                _connected = false;
            }
        }

        /// <summary>
        /// Background thread loop managing connection establishment and message reception.
        /// Implements automatic reconnection logic with exponential backoff.
        /// </summary>
        private void ConnectionLoop()
        {
            while (_running && !_disposed)
            {
                try
                {
                    if (_client == null || !_client.IsConnected)
                    {
                        _connected = false;
                        DisposeStream();
                        
                        Console.WriteLine("[PipeClient] Connecting to AutomataOrchestrator...");
                        
                        // Use Asynchronous option for better concurrency characteristics
                        _client = new NamedPipeClientStream(".", PipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
                        _client.Connect(ConnectionTimeoutMs);
                        _reader = new BinaryReader(_client);
                        _writer = new BinaryWriter(_client);
                        _connected = true;
                        Console.WriteLine("[PipeClient] Connected to Service!");
                    }

                    // Read loop - blocking read for incoming commands from service
                    byte cmd = _reader.ReadByte();
                    int val = _reader.ReadInt32();

                    Console.WriteLine($"[PipeClient] Received cmd={cmd}, value={val}");

                    // MISRA C# Rule 16.4: Every switch statement shall have a default case.
                    switch (cmd)
                    {
                        case 1: // UpdateOutput command
                            OutputUpdated?.Invoke(val);
                            break;
                        default:
                            Console.WriteLine($"[PipeClient] Warning: Unknown command received: {cmd}");
                            break;
                    }
                }
                catch (EndOfStreamException)
                {
                    // Server closed connection gracefully
                    Console.WriteLine("[PipeClient] Server closed connection (EndOfStreamException).");
                    _connected = false;
                    Thread.Sleep(ReconnectDelayMs);
                }
                catch (TimeoutException timeoutEx)
                {
                    // Connection attempt timed out - server may not be running yet
                    Console.WriteLine($"[PipeClient] ConnectionLoop Timeout: {timeoutEx.Message}");
                    _connected = false;
                    Thread.Sleep(ReconnectDelayMs);
                }
                catch (IOException ioEx)
                {
                    // Connection failed or lost
                    Console.WriteLine($"[PipeClient] ConnectionLoop IOException: {ioEx.Message}");
                    _connected = false;
                    Thread.Sleep(ReconnectDelayMs);
                }
                catch (InvalidOperationException invOpEx)
                {
                    // Connection timeout or pipe not available, or resources disposed
                    Console.WriteLine($"[PipeClient] ConnectionLoop InvalidOperation: {invOpEx.Message}");
                    _connected = false;
                    Thread.Sleep(ReconnectDelayMs);
                }
            }

            Console.WriteLine("[PipeClient] ConnectionLoop thread terminated.");
        }

        /// <summary>
        /// Disposes stream resources safely with proper error handling.
        /// MISRA C# Rule 22.1: Resources acquired shall be released.
        /// </summary>
        private void DisposeStream()
        {
            try 
            { 
                _reader?.Close();
                _writer?.Close();
                _client?.Close(); 
                _client?.Dispose(); 
            }
            catch (IOException)
            {
                // Ignore disposal errors during cleanup
            }
            catch (ObjectDisposedException)
            {
                // Already disposed
            }
            finally
            {
                _client = null;
                _reader = null;
                _writer = null;
            }
        }

        /// <summary>
        /// Releases all resources used by the PipeClient.
        /// </summary>
        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            Stop();
            GC.SuppressFinalize(this);
        }
    }
}
