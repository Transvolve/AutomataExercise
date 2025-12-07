using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.IO;
using System.Xml.Linq;

namespace Automata.Tests
{
    /// <summary>
    /// Tests to verify each application targets the correct .NET Framework version.
    /// These tests validate the runtime configuration files generated during build.
    /// ISO/IEC 62304 Clause 5.5.3: Software unit verification.
    /// </summary>
    [TestClass]
    public class FrameworkVersionTests
    {
        private static readonly string SolutionDir = GetSolutionDirectory();
        
        private static string GetSolutionDirectory()
        {
            // Navigate from test bin folder to solution root
            string currentDir = AppDomain.CurrentDomain.BaseDirectory;
            DirectoryInfo dir = new DirectoryInfo(currentDir);
            
            // Go up until we find the solution file
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "Automata.sln")))
            {
                dir = dir.Parent;
            }
            
            return dir?.FullName ?? throw new InvalidOperationException("Could not find solution directory");
        }

        /// <summary>
        /// Verifies Automata.Background targets .NET Framework 3.5 (CLR 2.0).
        /// MISRA C# Rule 1.3: Traceable to REQ-VER-001.
        /// </summary>
        [TestMethod]
        public void AutomataBackground_ShouldTargetNetFramework35()
        {
            // Arrange
            string configPath = Path.Combine(SolutionDir, 
                "Automata.Background", "bin", "Debug", "net35", "Automata.Background.exe.config");
            
            // Skip if build artifacts don't exist
            if (!File.Exists(configPath))
            {
                Assert.Inconclusive($"Build output not found at: {configPath}. Run build first.");
                return;
            }

            // Act
            XDocument config = XDocument.Load(configPath);
            XElement? supportedRuntime = config.Root?
                .Element("startup")?
                .Element("supportedRuntime");

            // Assert
            Assert.IsNotNull(supportedRuntime, "supportedRuntime element should exist");
            
            string? version = supportedRuntime.Attribute("version")?.Value;
            Assert.IsNotNull(version, "version attribute should exist");
            
            // CLR 2.0.50727 hosts .NET Framework 2.0, 3.0, and 3.5
            Assert.IsTrue(version.StartsWith("v2.0"), 
                $"Expected CLR v2.0.x for .NET 3.5, but found: {version}");
        }

        /// <summary>
        /// Verifies Automata.Foreground targets .NET Framework 4.0.
        /// MISRA C# Rule 1.3: Traceable to REQ-VER-002.
        /// </summary>
        [TestMethod]
        public void AutomataForeground_ShouldTargetNetFramework40()
        {
            // Arrange
            string configPath = Path.Combine(SolutionDir, 
                "Automata.Foreground", "bin", "Debug", "net40", "Automata.Foreground.exe.config");
            
            // Skip if build artifacts don't exist
            if (!File.Exists(configPath))
            {
                Assert.Inconclusive($"Build output not found at: {configPath}. Run build first.");
                return;
            }

            // Act
            XDocument config = XDocument.Load(configPath);
            XElement? supportedRuntime = config.Root?
                .Element("startup")?
                .Element("supportedRuntime");

            // Assert
            Assert.IsNotNull(supportedRuntime, "supportedRuntime element should exist");
            
            string? version = supportedRuntime.Attribute("version")?.Value;
            string? sku = supportedRuntime.Attribute("sku")?.Value;
            
            Assert.IsNotNull(version, "version attribute should exist");
            Assert.AreEqual("v4.0", version, $"Expected CLR v4.0 for .NET 4.0, but found: {version}");
            
            Assert.IsNotNull(sku, "sku attribute should exist for .NET 4.x");
            Assert.IsTrue(sku.Contains("Version=v4.0"), 
                $"Expected .NETFramework,Version=v4.0 in sku, but found: {sku}");
        }

        /// <summary>
        /// Verifies Automata.Service targets .NET 8.0.
        /// MISRA C# Rule 1.3: Traceable to REQ-VER-003.
        /// </summary>
        [TestMethod]
        public void AutomataService_ShouldTargetNet80()
        {
            // Arrange
            string configPath = Path.Combine(SolutionDir, 
                "Automata.Service", "bin", "Debug", "net8.0", "Automata.Service.runtimeconfig.json");
            
            // Skip if build artifacts don't exist
            if (!File.Exists(configPath))
            {
                Assert.Inconclusive($"Build output not found at: {configPath}. Run build first.");
                return;
            }

            // Act
            string jsonContent = File.ReadAllText(configPath);
            
            // Assert - Verify tfm and framework version
            Assert.IsTrue(jsonContent.Contains("\"tfm\": \"net8.0\""), 
                "runtimeconfig.json should specify tfm as net8.0");
            Assert.IsTrue(jsonContent.Contains("\"version\": \"8.0."), 
                "runtimeconfig.json should specify framework version 8.0.x");
        }

        /// <summary>
        /// Verifies all three applications have their build outputs present.
        /// </summary>
        [TestMethod]
        public void AllApplications_ShouldHaveBuildOutput()
        {
            // Arrange
            string[] expectedExes = new[]
            {
                Path.Combine(SolutionDir, "Automata.Background", "bin", "Debug", "net35", "Automata.Background.exe"),
                Path.Combine(SolutionDir, "Automata.Foreground", "bin", "Debug", "net40", "Automata.Foreground.exe"),
                Path.Combine(SolutionDir, "Automata.Service", "bin", "Debug", "net8.0", "Automata.Service.exe")
            };

            // Act & Assert
            foreach (string exePath in expectedExes)
            {
                Assert.IsTrue(File.Exists(exePath), 
                    $"Expected executable not found: {Path.GetFileName(exePath)} at {exePath}");
            }
        }

        /// <summary>
        /// Verifies project files specify correct target frameworks.
        /// </summary>
        [TestMethod]
        public void ProjectFiles_ShouldSpecifyCorrectTargetFrameworks()
        {
            // Test Automata.Background targets net35
            string backgroundProj = Path.Combine(SolutionDir, "Automata.Background", "Automata.Background.csproj");
            Assert.IsTrue(File.Exists(backgroundProj), "Automata.Background.csproj should exist");
            string backgroundContent = File.ReadAllText(backgroundProj);
            Assert.IsTrue(backgroundContent.Contains("<TargetFramework>net35</TargetFramework>"), 
                "Automata.Background should target net35");

            // Test Automata.Foreground targets net40
            string foregroundProj = Path.Combine(SolutionDir, "Automata.Foreground", "Automata.Foreground.csproj");
            Assert.IsTrue(File.Exists(foregroundProj), "Automata.Foreground.csproj should exist");
            string foregroundContent = File.ReadAllText(foregroundProj);
            Assert.IsTrue(foregroundContent.Contains("<TargetFramework>net40</TargetFramework>"), 
                "Automata.Foreground should target net40");

            // Test Automata.Service targets net8.0
            string serviceProj = Path.Combine(SolutionDir, "Automata.Service", "Automata.Service.csproj");
            Assert.IsTrue(File.Exists(serviceProj), "Automata.Service.csproj should exist");
            string serviceContent = File.ReadAllText(serviceProj);
            Assert.IsTrue(serviceContent.Contains("<TargetFramework>net8.0</TargetFramework>"), 
                "Automata.Service should target net8.0");
        }
    }
}
