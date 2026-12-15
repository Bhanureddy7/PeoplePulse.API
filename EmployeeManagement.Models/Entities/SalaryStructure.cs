namespace EmployeeManagement.Models.Entities;

public class SalaryStructure
{
    public int Id { get; set; }

    public int EmployeeId { get; set; }

    public Employee? Employee { get; set; }

    public decimal BasicSalary { get; set; }

    public decimal Hra { get; set; }

    public decimal Allowances { get; set; }

    public decimal Deductions { get; set; }

    public DateTime EffectiveFrom { get; set; } = DateTime.UtcNow;

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
