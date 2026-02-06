using System.IO;
using System.Linq;
using System.Xml.Linq;
using NUnit.Framework;
using XMLProject.Models;
using XMLProject.Services;

namespace XMLProject.Tests
{
    [TestFixture]
    public class PayrollServiceTests
    {
        private IParser _parser = null!;
        private IPayrollService _payroll = null!;
        private IXsltTransformer _xslt = null!;
        private string _dataDir = null!;

        [SetUp]
        public void SetUp()
        {
            _parser = new AmountParser();
            _payroll = new PayrollService(_parser);
            _xslt = new XsltTransformer();
            _dataDir = Path.Combine(TestContext.CurrentContext.TestDirectory, "Data");
        }

        [Test]
        public void UpdatePayTotal_AddsTotalAmountAttribute_ForData1()
        {
            var source = Path.Combine(_dataDir, "Data1.xml");
            var temp = CopyToTemp(source);
            var total = _payroll.UpdatePayTotal(temp);
            var doc = XDocument.Load(temp);
            var attr = (string?)doc.Root?.Attribute("totalAmount");
            Assert.That(attr, Is.Not.Null);
            var parsedTotal = _parser.Parse(attr);
            Assert.That(parsedTotal, Is.EqualTo(total));
        }

        [Test]
        public void UpdateEmployeesTotals_AddsTotalSalary_ForEachEmployee()
        {
            var source = Path.Combine(_dataDir, "Data1.xml");
            var transformed = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName() + ".employees.xml");
            var xsltPath = Path.Combine(TestContext.CurrentContext.TestDirectory, "Employees.xslt");
            _xslt.Transform(source, xsltPath, transformed);
            _payroll.UpdateEmployeesTotals(transformed);
            var doc = XDocument.Load(transformed);
            var employees = doc.Root?.Elements("Employee").ToList() ?? new();
            Assert.That(employees, Is.Not.Empty);
            foreach (var employee in employees)
            {
                var salaries = employee.Elements("salary");
                var expected = salaries.Select(s => _parser.Parse((string?)s.Attribute("amount"))).Sum();
                var totalAttr = (string?)employee.Attribute("totalSalary");
                Assert.That(totalAttr, Is.Not.Null);
                var actual = _parser.Parse(totalAttr);
                Assert.That(actual, Is.EqualTo(expected));
            }
        }

        [Test]
        public void AggregateByMonth_CalculatesTotals_ForData1()
        {
            var source = Path.Combine(_dataDir, "Data1.xml");
            var result = _payroll.AggregateByMonth(source);
            Assert.Multiple(() =>
            {
                Assert.That(result.ContainsKey("january"));
                Assert.That(result.ContainsKey("february"));
                Assert.That(result.ContainsKey("march"));
                Assert.That(result["january"], Is.GreaterThan(0));
                Assert.That(result["february"], Is.GreaterThan(0));
                Assert.That(result["march"], Is.GreaterThan(0));
            });
        }

        [Test]
        public void AggregateByMonth_UsesParentMonth_ForData2()
        {
            var source = Path.Combine(_dataDir, "Data2.xml");
            var result = _payroll.AggregateByMonth(source);
            Assert.Multiple(() =>
            {
                Assert.That(result.ContainsKey("january"));
                Assert.That(result.ContainsKey("february"));
                Assert.That(result.ContainsKey("march"));
            });
        }

        [Test]
        public void ReadEmployees_ReadsFromTransformedEmployees()
        {
            var source = Path.Combine(_dataDir, "Data1.xml");
            var transformed = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName() + ".employees.xml");
            var xsltPath = Path.Combine(TestContext.CurrentContext.TestDirectory, "Employees.xslt");
            _xslt.Transform(source, xsltPath, transformed);
            _payroll.UpdateEmployeesTotals(transformed);
            var employees = _payroll.ReadEmployees(transformed).ToList();
            Assert.That(employees, Is.Not.Empty);
            foreach (var employee in employees)
            {
                Assert.Multiple(() =>
                {
                    Assert.That(string.IsNullOrWhiteSpace(employee.Name), Is.False);
                    Assert.That(string.IsNullOrWhiteSpace(employee.Surname), Is.False);
                    Assert.That(employee.Salaries, Is.Not.Empty);
                });
                var sum = employee.Salaries.Sum(s => s.Amount);
                Assert.That(employee.Total, Is.EqualTo(sum));
            }
        }

        [Test]
        public void AddItemToPay_AddsNewItem_WithCorrectAttributes()
        {
            var source = Path.Combine(_dataDir, "Data1.xml");
            var temp = CopyToTemp(source);
            var initialCount = XDocument.Load(temp).Descendants("item").Count();

            _payroll.AddItemToPay(temp, "Name", "Surname", "1500,50", "april");

            var doc = XDocument.Load(temp);
            var items = doc.Descendants("item").ToList();
            Assert.That(items, Has.Count.EqualTo(initialCount + 1));
            var added = items.Last();
            Assert.Multiple(() =>
            {
                Assert.That((string?)added.Attribute("name"), Is.EqualTo("Name"));
                Assert.That((string?)added.Attribute("surname"), Is.EqualTo("Surname"));
                Assert.That(_parser.Parse((string?)added.Attribute("amount")), Is.EqualTo(1500.50m));
                Assert.That((string?)added.Attribute("mount"), Is.EqualTo("april"));
            });
        }

        [Test]
        public void AddItemToPay_ThenUpdatePayTotal_IncludesNewAmount()
        {
            var source = Path.Combine(_dataDir, "Data1.xml");
            var temp = CopyToTemp(source);
            var totalBefore = _payroll.AggregateByMonth(temp).Values.Sum();

            _payroll.AddItemToPay(temp, "Name", "Surname", "1000", "march");
            var totalAfter = _payroll.UpdatePayTotal(temp);

            Assert.That(totalAfter, Is.EqualTo(totalBefore + 1000m));
            var doc = XDocument.Load(temp);
            Assert.That((string?)doc.Root?.Attribute("totalAmount"), Is.Not.Null);
        }

        [Test]
        public void AddItemToPay_ThenXsltAndRefresh_NewEmployeeAppearsInOutput()
        {
            var source = Path.Combine(_dataDir, "Data1.xml");
            var temp = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName() + ".xml");
            File.Copy(source, temp, true);
            var xsltPath = Path.Combine(TestContext.CurrentContext.TestDirectory, "Employees.xslt");
            var transformed = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName() + ".employees.xml");

            _payroll.AddItemToPay(temp, "Name", "Surname", "2500", "january");
            _xslt.Transform(temp, xsltPath, transformed);
            _payroll.UpdateEmployeesTotals(transformed);
            _payroll.UpdatePayTotal(temp);

            var employees = _payroll.ReadEmployees(transformed).ToList();
            var person = employees.FirstOrDefault(e => e.Name == "Name" && e.Surname == "Surname");
            Assert.That(person, Is.Not.Null);
            Assert.Multiple(() =>
            {
                Assert.That(person!.Total, Is.EqualTo(2500m));
                Assert.That(person.Salaries, Has.One.Items);
            });
            Assert.Multiple(() =>
            {
                Assert.That(person.Salaries[0].Month, Is.EqualTo("january"));
                Assert.That(person.Salaries[0].Amount, Is.EqualTo(2500m));
            });
        }

        private static string CopyToTemp(string source)
        {
            var target = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName() + Path.GetExtension(source));
            File.Copy(source, target, true);
            return target;
        }
    }
}
