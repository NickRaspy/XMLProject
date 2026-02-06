using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using XMLProject.Models;

namespace XMLProject.Services
{
    public interface IPayrollService
    {
        void UpdateEmployeesTotals(string employeesXmlPath);
        decimal UpdatePayTotal(string payXmlPath);
        IDictionary<string, decimal> AggregateByMonth(string payXmlPath);
        IEnumerable<EmployeeDto> ReadEmployees(string employeesXmlPath);
        void AddItemToPay(string payXmlPath, string name, string surname, string amount, string mount);
    }

    public class PayrollService(IParser parser) : IPayrollService
    {
        private const string EmployeeElement = "Employee";
        private const string SalaryElement = "salary";
        private const string ItemElement = "item";
        private const string PayElement = "Pay";
        private const string AmountAttribute = "amount";
        private const string TotalSalaryAttribute = "totalSalary";
        private const string TotalAmountAttribute = "totalAmount";
        private const string NameAttribute = "name";
        private const string SurnameAttribute = "surname";
        private const string MountAttribute = "mount";

        public void UpdateEmployeesTotals(string employeesXmlPath)
        {
            var doc = XDocument.Load(employeesXmlPath);
            var employees = doc.Root?.Elements(EmployeeElement) ?? [];
            foreach (var employee in employees)
            {
                var salaries = employee.Elements(SalaryElement);
                var total = salaries.Select(s => parser.Parse((string?)s.Attribute(AmountAttribute))).Sum();
                employee.SetAttributeValue(TotalSalaryAttribute, parser.Format(total));
            }
            doc.Save(employeesXmlPath);
        }

        public decimal UpdatePayTotal(string payXmlPath)
        {
            var doc = XDocument.Load(payXmlPath);
            var items = doc.Descendants(ItemElement);
            var total = items.Select(i => parser.Parse((string?)i.Attribute(AmountAttribute))).Sum();
            var root = doc.Root ?? new XElement(PayElement);
            
            root.SetAttributeValue(TotalAmountAttribute, parser.Format(total));
            
            if (doc.Root == null) doc.Add(root);
            
            doc.Save(payXmlPath);
            
            return total;
        }

        public IDictionary<string, decimal> AggregateByMonth(string payXmlPath)
        {
            var doc = XDocument.Load(payXmlPath);
            var items = doc.Descendants(ItemElement);
            return items.GroupBy(GetItemMonth)
                .ToDictionary(
                    g => g.Key, 
                    g => g.Select(i => parser.Parse((string?)i.Attribute(AmountAttribute))).Sum()
                );
        }

        public IEnumerable<EmployeeDto> ReadEmployees(string employeesXmlPath)
        {
            var doc = XDocument.Load(employeesXmlPath);
            var employees = doc.Root?.Elements(EmployeeElement) ?? Enumerable.Empty<XElement>();
            
            foreach (var employee in employees)
            {
                var name = (string?)employee.Attribute(NameAttribute) ?? string.Empty;
                var surname = (string?)employee.Attribute(SurnameAttribute) ?? string.Empty;
                var salaryNodes = employee.Elements(SalaryElement);
                var salaries = salaryNodes
                    .Select(s => new SalaryEntry(GetSalaryMonth(s), parser.Parse((string?)s.Attribute(AmountAttribute))))
                    .ToList();
                var totalAttr = (string?)employee.Attribute(TotalSalaryAttribute);
                var total = totalAttr != null ? parser.Parse(totalAttr) : salaries.Sum(s => s.Amount);
                
                yield return new EmployeeDto(name, surname, total, salaries);
            }
        }

        public void AddItemToPay(string payXmlPath, string name, string surname, string amount, string mount)
        {
            var fullPath = Path.GetFullPath(payXmlPath);
            var doc = XDocument.Load(fullPath);
            var root = doc.Root ?? new XElement(PayElement);
            if (doc.Root == null) doc.Add(root);

            var amountValue = parser.Parse(amount);
            var item = new XElement(ItemElement,
                new XAttribute(NameAttribute, name ?? string.Empty),
                new XAttribute(SurnameAttribute, surname ?? string.Empty),
                new XAttribute(AmountAttribute, parser.Format(amountValue)),
                new XAttribute(MountAttribute, mount ?? string.Empty));
            root.Add(item);
            doc.Save(fullPath);
        }

        private static string GetItemMonth(XElement item)
        {
            var parent = item.Parent;
            
            if (parent != null && parent.Name.LocalName != PayElement)
                return parent.Name.LocalName;
            
            return (string?)item.Attribute(MountAttribute) ?? string.Empty;
        }

        private static string GetSalaryMonth(XElement salary)
        {
            return (string?)salary.Attribute(MountAttribute) ?? string.Empty;
        }
    }
}