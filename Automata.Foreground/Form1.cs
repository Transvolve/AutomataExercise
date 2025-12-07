using System;
using System.Configuration;
using System.Windows.Forms;
using Automata.Foreground.Core;

namespace Automata.Foreground
{
    /// <summary>
    /// Main foreground application UI for Automata system.
    /// Provides real-time input/output synchronization with the Orchestrator service.
    /// </summary>
    public partial class Form1 : Form
    {
        private TextBox txtInput;
        private Label lblOutput;
        private Label lblResult;
        private Label lblStatus;
        private PipeClient _client;
        private Timer _statusUpdateTimer;
        private bool _isShuttingDown;

        public Form1()
        {
            InitializeComponent();
            _isShuttingDown = false;
            SetupControls();
            InitializeClient();
            LoadConfig();
        }

        /// <summary>
        /// Initializes the pipe client with proper logging and event handling.
        /// </summary>
        private void InitializeClient()
        {
            try
            {
                Console.WriteLine("[Foreground] Starting application...");
                _client = new PipeClient();
                _client.OutputUpdated += OnOutputUpdated;
                _client.Start();
                Console.WriteLine("[Foreground] PipeClient started successfully.");
                
                // Setup status update timer for connection status display
                _statusUpdateTimer = new Timer();
                _statusUpdateTimer.Interval = 500;
                _statusUpdateTimer.Tick += (s, e) => UpdateConnectionStatus();
                _statusUpdateTimer.Start();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Foreground] Error initializing PipeClient: {ex.Message}");
                MessageBox.Show($"Failed to initialize communication: {ex.Message}", "Initialization Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Sets up all UI controls dynamically.
        /// Removed send button in favor of real-time input synchronization.
        /// </summary>
        private void SetupControls()
        {
            this.Text = "Automata Foreground (.NET 4.0)";
            this.Size = new System.Drawing.Size(450, 280);
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.StartPosition = FormStartPosition.CenterScreen;
            
            // Input label
            Label lblPrompt = new Label();
            lblPrompt.Text = "Input (Integer):";
            lblPrompt.Top = 20;
            lblPrompt.Left = 20;
            lblPrompt.Width = 120;
            
            // Input text box with real-time sending
            txtInput = new TextBox();
            txtInput.Top = 20;
            txtInput.Left = 150;
            txtInput.Width = 100;
            txtInput.TextChanged += TxtInput_TextChanged;
            txtInput.KeyPress += TxtInput_KeyPress;

            // Output label
            lblResult = new Label();
            lblResult.Text = "Output:";
            lblResult.Top = 60;
            lblResult.Left = 20;
            lblResult.Width = 120;

            // Output value display
            lblOutput = new Label();
            lblOutput.Text = "—";
            lblOutput.Top = 60;
            lblOutput.Left = 150;
            lblOutput.Width = 100;
            lblOutput.AutoSize = false;
            lblOutput.BorderStyle = BorderStyle.FixedSingle;
            lblOutput.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            lblOutput.Height = 23;
            lblOutput.Font = new System.Drawing.Font(lblOutput.Font, System.Drawing.FontStyle.Bold);

            // Connection status indicator
            lblStatus = new Label();
            lblStatus.Text = "Status: Initializing...";
            lblStatus.Top = 110;
            lblStatus.Left = 20;
            lblStatus.Width = 300;
            lblStatus.ForeColor = System.Drawing.Color.Orange;

            this.Controls.Add(lblPrompt);
            this.Controls.Add(txtInput);
            this.Controls.Add(lblResult);
            this.Controls.Add(lblOutput);
            this.Controls.Add(lblStatus);
            
            // Cascade shutdown: closes all 3 apps when Foreground window closes
            this.FormClosing += Form1_FormClosing;
        }

        /// <summary>
        /// Handles form closing event with cascade shutdown coordination.
        /// Prevents form from closing until other apps are signaled to shutdown.
        /// </summary>
        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (_isShuttingDown)
            {
                // Allow closing after cascade shutdown is initiated
                return;
            }

            // Prevent form from closing immediately
            e.Cancel = true;
            _isShuttingDown = true;

            Console.WriteLine("[Foreground] Application closing - initiating cascade shutdown...");
            
            // Cleanup Foreground resources first
            if (_statusUpdateTimer != null)
            {
                _statusUpdateTimer.Stop();
                _statusUpdateTimer.Dispose();
            }
            _client?.Stop();
            _client?.Dispose();
            
            // Hide the window immediately so user sees instant feedback
            this.Hide();
            this.ShowInTaskbar = false;
            
            // Perform cascade shutdown on a background thread
            System.Threading.Thread shutdownThread = new System.Threading.Thread(() =>
            {
                try
                {
                    // Execute cascade shutdown
                    ShutdownManager.InitiateCascadeShutdown();
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[Foreground] Error during cascade shutdown: {ex.Message}");
                }
                finally
                {
                    // Now allow the form to close
                    this.Invoke(new Action(() =>
                    {
                        this.Close();
                    }));
                }
            })
            {
                IsBackground = true,
                Name = "CascadeShutdownThread"
            };
            
            shutdownThread.Start();
        }

        /// <summary>
        /// Updates the connection status indicator color and text.
        /// </summary>
        private void UpdateConnectionStatus()
        {
            if (this.InvokeRequired)
            {
                this.BeginInvoke(new Action(UpdateConnectionStatus));
                return;
            }

            if (_client?.IsConnected ?? false)
            {
                lblStatus.Text = "Status: Connected ?";
                lblStatus.ForeColor = System.Drawing.Color.Green;
            }
            else
            {
                lblStatus.Text = "Status: Disconnected ?";
                lblStatus.ForeColor = System.Drawing.Color.Red;
            }
        }

        /// <summary>
        /// Validates input to allow only integers (including negative values).
        /// </summary>
        private void TxtInput_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar) && (e.KeyChar != '-'))
            {
                e.Handled = true;
            }
            // Prevent multiple minus signs
            if ((e.KeyChar == '-') && ((sender as TextBox).Text.IndexOf('-') > -1))
            {
                e.Handled = true;
            }
        }

        /// <summary>
        /// Loads default configuration value if available from app.config.
        /// </summary>
        private void LoadConfig()
        {
            try
            {
                string defaultVal = ConfigurationManager.AppSettings["DefaultValue"];
                if (!string.IsNullOrEmpty(defaultVal))
                {
                    Console.WriteLine($"[Foreground] Loaded config default value: {defaultVal}");
                    txtInput.Text = defaultVal;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Foreground] Config load warning: {ex.Message}");
                // Non-critical error, continue without default value
            }
        }

        /// <summary>
        /// Sends input value to the Orchestrator service whenever the text changes.
        /// This provides real-time synchronization without requiring a send button.
        /// </summary>
        private void TxtInput_TextChanged(object sender, EventArgs e)
        {
            // Handle empty input gracefully
            if (string.IsNullOrWhiteSpace(txtInput.Text))
            {
                lblOutput.Text = "—";
                return;
            }
            
            if (int.TryParse(txtInput.Text, out int val))
            {
                _client?.SendInput(val);
            }
            else
            {
                // Input is not a valid integer (e.g., just "-")
                lblOutput.Text = "—";
            }
        }

        /// <summary>
        /// Updates the output label when a response is received from the service.
        /// Marshals the call to the UI thread if necessary.
        /// </summary>
        private void OnOutputUpdated(int newValue)
        {
            if (this.InvokeRequired)
            {
                this.BeginInvoke(new Action<int>(OnOutputUpdated), newValue);
                return;
            }
            
            lblOutput.Text = newValue.ToString();
        }
    }
}
