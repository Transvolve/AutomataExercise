using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Automata.Foreground
{
    static class Program
    {
        // Allocate console for debug output in WinForms app
        [DllImport("kernel32.dll")]
        private static extern bool AllocConsole();
        
        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            // Allocate console for debug visibility
            AllocConsole();
            Console.WriteLine("[Foreground] Starting application...");
            
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new Form1());
        }    
    }
}
