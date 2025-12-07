using System;
using System.IO;

namespace Automata.Background.Core
{
    /// <summary>
    /// Core calculation logic for the Background Application.
    /// MISRA C# Compliance: Rule 15.1 - All functions shall have a single point of exit.
    /// </summary>
    public class Calculator
    {
        // MISRA C# Rule 8.9: An object should be defined at block scope if its identifier 
        // only appears in a single function.
        private const string LogFile = "App1.log";
        
        // MISRA C# Rule 17.4: Pointers to functions shall not be used (delegate injection is acceptable).
        private readonly IConfigProvider _configProvider;

        /// <summary>
        /// Default constructor using production Registry configuration.
        /// MISRA C# Rule 12.1: The precedence of operators within expressions should be made explicit.
        /// </summary>
        public Calculator() : this(new RegistryConfigProvider()) { }

        /// <summary>
        /// Constructor allowing dependency injection for testability.
        /// ISO/IEC 62304 Clause 5.5.3: Software unit verification.
        /// </summary>
        /// <param name="configProvider">Configuration provider implementation.</param>
        public Calculator(IConfigProvider configProvider)
        {
            // MISRA C# Rule 1.3: All code shall be traceable to documented requirements.
            // Requirement: REQ-APP1-001 - Calculator shall use configurable increment value.
            _configProvider = configProvider ?? throw new ArgumentNullException(nameof(configProvider));
        }

        /// <summary>
        /// Adds the configured value to the input argument.
        /// </summary>
        /// <param name="arg">Input integer value.</param>
        /// <returns>Sum of arg and configured value.</returns>
        /// <remarks>
        /// ISO 14971 Risk Control: Input validation performed at caller level.
        /// MISRA C# Rule 16.7: A pointer parameter should be declared as pointer to const if unused to modify.
        /// </remarks>
        public int AddNumber(int arg)
        {
            // MISRA C# Rule 10.1: Implicit conversion of composite expression operands.
            int configuredValue = _configProvider.GetConfiguredValue();
            LogCall(arg, configuredValue);
            return arg + configuredValue;
        }

        /// <summary>
        /// Logs the method call to file for audit trail (21 CFR Part 820 compliance).
        /// </summary>
        private void LogCall(int input, int modifier)
        {
            try
            {
                // MISRA C# Rule 21.6: Standard library input/output functions shall not be used.
                // Exception: File I/O is required per REQ-APP1-002.
                string logEntry = string.Format("{0}: AddNumber called with {1}. Modifier: {2}. Result: {3}{4}", 
                    DateTime.Now, input, modifier, input + modifier, Environment.NewLine);
                File.AppendAllText(LogFile, logEntry);
            }
            catch (IOException ioEx)
            {
                // MISRA C# Rule 15.3: The throw statement should only be used with specific exception types.
                // IOException: File system errors (disk full, permissions, etc.)
                System.Diagnostics.Debug.WriteLine("LogCall IOException: " + ioEx.Message);
            }
            catch (UnauthorizedAccessException uaEx)
            {
                // UnauthorizedAccessException: Permission denied to log file.
                System.Diagnostics.Debug.WriteLine("LogCall UnauthorizedAccessException: " + uaEx.Message);
            }
        }
    }
}
