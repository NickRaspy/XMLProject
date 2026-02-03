using System.Collections.Generic;

namespace XMLProject.Models
{
    public record SalaryEntry(string Month, decimal Amount);

    public class EmployeeDto(string name, string surname, decimal total, IReadOnlyList<SalaryEntry> salaries)
    {
        public string Name { get; } = name;
        public string Surname { get; } = surname;
        public decimal Total { get; } = total;
        public IReadOnlyList<SalaryEntry> Salaries { get; } = salaries;
    }
}
