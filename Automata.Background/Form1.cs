using System;
using System.Drawing;
using System.IO;
using System.IO.Pipes;
using System.Threading;
using System.Windows.Forms;
using Automata.Background.Core;

namespace Automata.Background
{
    /// <summary>
    /// Background application form - runs in system tray.
    /// Hosts the PipeHost (Orchestrator service) for inter-app communication.
    /// </summary>
    public partial class Form1 : Form
    {
        private PipeHost _host;
        private NotifyIcon _notifyIcon;
        private Thread _shutdownListenerThread;
        private volatile bool _shutdownRequested;

        public Form1()
        {
            InitializeComponent();
            InitializeCustomComponents();
            StartHost();
            StartShutdownListener();
        }

        private void InitializeCustomComponents()
        {
            // Setup Tray Icon
            _notifyIcon = new NotifyIcon();
            _notifyIcon.Icon = SystemIcons.Application;
            _notifyIcon.Text = "Automata Background App";
            _notifyIcon.Visible = true;

            ContextMenu menu = new ContextMenu();
            menu.MenuItems.Add("Exit", (s, e) => {
                _shutdownRequested = true;
                _host?.Stop();
                Application.Exit(); 
            });
            _notifyIcon.ContextMenu = menu;

            // Hide Form
            this.ShowInTaskbar = false;
            this.WindowState = FormWindowState.Minimized;
            this.Load += (s, e) => this.Visible = false;
        }

        /// <summary>
        /// Starts the PipeHost server.
        /// </summary>
        private void StartHost()
        {
            _host = new PipeHost();
            _host.Start();
            Console.WriteLine("[Background] PipeHost started.");
        }

        /// <summary>
        /// Starts a background thread that listens for shutdown signals from Foreground app.
        /// </summary>
        private void StartShutdownListener()
        {
            _shutdownListenerThread = new Thread(ListenForShutdownSignal)
            {
                IsBackground = true,
                Name = "ShutdownListenerThread"
            };
            _shutdownListenerThread.Start();
        }

        /// <summary>
        /// Listens for shutdown signal on a named pipe.
        /// When signal received, gracefully shuts down this application.
        /// </summary>
        private void ListenForShutdownSignal()
        {
            const string shutdownPipeName = "AutomataBackground";
            
            while (!_shutdownRequested)
            {
                try
                {
                    using (var pipeServer = new NamedPipeServerStream(shutdownPipeName, PipeDirection.In, 1, PipeTransmissionMode.Byte))
                    {
                        Console.WriteLine("[Background] Listening for shutdown signal...");
                        pipeServer.WaitForConnection();
                        
                        using (var reader = new System.IO.BinaryReader(pipeServer))
                        {
                            byte signal = reader.ReadByte();
                            if (signal == 255) // Shutdown signal
                            {
                                Console.WriteLine("[Background] Received shutdown signal from Foreground app.");
                                _shutdownRequested = true;
                                
                                // Close on UI thread
                                this.Invoke(new Action(() =>
                                {
                                    _host?.Stop();
                                    Application.Exit();
                                }));
                                break;
                            }
                        }
                    }
                }
                catch (IOException ex)
                {
                    Console.WriteLine($"[Background] Shutdown listener IO error: {ex.Message}");
                    Thread.Sleep(1000);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[Background] Shutdown listener error: {ex.GetType().Name} - {ex.Message}");
                    Thread.Sleep(1000);
                }
            }
            
            Console.WriteLine("[Background] Shutdown listener thread terminated.");
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _shutdownRequested = true;
            
            if (_notifyIcon != null)
            {
                _notifyIcon.Visible = false;
                _notifyIcon.Dispose();
            }
            if (_host != null)
            {
                _host.Stop();
            }
            base.OnFormClosing(e);
        }
    }
}
