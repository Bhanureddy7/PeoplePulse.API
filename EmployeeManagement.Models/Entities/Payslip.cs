namespace EmployeeManagement.Models.Entities;

public class Payslip
{
    public int Id { get; set; }

    public int EmployeeId { get; set; }

    public Employee? Employee { get; set; }

    public int Month { get; set; }

    public int Year { get; set; }

    public decimal BasicSalary { get; set; }

    public decimal Hra { get; set; }

    public decimal Allowances { get; set; }

    public decimal GrossPay { get; set; }

    public decimal TotalDeductions { get; set; }

    public decimal NetPay { get; set; }

    public string Status { get; set; } = "Generated";

    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
