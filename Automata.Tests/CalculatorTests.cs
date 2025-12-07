using Automata.Background.Core;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Automata.Tests
{
    public class MockConfigProvider : IConfigProvider
    {
        public int ValueToReturn { get; set; }
        public int GetConfiguredValue() => ValueToReturn;
    }

    [TestClass]
    public class CalculatorTests
    {
        [TestMethod]
        public void AddNumber_WithConfiguredValue5_ReturnsArgPlus5()
        {
            // Arrange
            var mockConfig = new MockConfigProvider { ValueToReturn = 5 };
            var calculator = new Calculator(mockConfig);

            // Act
            int result = calculator.AddNumber(10);

            // Assert
            Assert.AreEqual(15, result);
        }

        [TestMethod]
        public void AddNumber_WithNegativeArg_ReturnsCorrectSum()
        {
            // Arrange
            var mockConfig = new MockConfigProvider { ValueToReturn = 10 };
            var calculator = new Calculator(mockConfig);

            // Act
            int result = calculator.AddNumber(-5);

            // Assert
            Assert.AreEqual(5, result);
        }

        [TestMethod]
        public void AddNumber_WithZeroConfig_ReturnsArg()
        {
            // Arrange
            var mockConfig = new MockConfigProvider { ValueToReturn = 0 };
            var calculator = new Calculator(mockConfig);

            // Act
            int result = calculator.AddNumber(123);

            // Assert
            Assert.AreEqual(123, result);
        }
    }
}
