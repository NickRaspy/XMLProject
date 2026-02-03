using NUnit.Framework;
using XMLProject.Services;

namespace XMLProject.Tests
{
    [TestFixture]
    public class AmountParserTests
    {
        private IParser _parser = null!;

        [SetUp]
        public void SetUp()
        {
            _parser = new AmountParser();
        }

        [TestCase("2000.0", 2000.0)]
        [TestCase("3001,10", 3001.10)]
        [TestCase("1001.1", 1001.1)]
        [TestCase(" 1001.1 ", 1001.1)]
        [TestCase(null, 0)]
        [TestCase("", 0)]
        public void Parse_ParsesVariousFormats(string? input, decimal expected)
        {
            var result = _parser.Parse(input);
            Assert.That(result, Is.EqualTo(expected));
        }

        [TestCase(0)]
        [TestCase(2000.0)]
        [TestCase(3001.10)]
        public void Format_UsesInvariant(decimal value)
        {
            var formatted = _parser.Format(value);
            Assert.That(formatted, Is.EqualTo(value.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        }
    }
}
