using Microsoft.EntityFrameworkCore;

namespace Erp.Hr;

public static class Seeder
{
    public static async Task SeedIfEmpty(HrDbContext db)
    {
        if (db.Departments.Any()) return;
        // hr
        var production = new Department { Name = "Production" };
        var sales = new Department { Name = "Sales" };
        var financeDept = new Department { Name = "Finance" };
        var carpenter = new Position { Title = "Carpenter", Department = production };
        var woodFinisher = new Position { Title = "Wood Finisher", Department = production };
        var salesRep = new Position { Title = "Sales Representative", Department = sales };
        var accountant = new Position { Title = "Accountant", Department = financeDept };
        var employees = new[]
        {
            new Employee { FirstName = "Karim", LastName = "Nasser", Email = "karim.nasser@luminawoodworks.example", HireDate = new DateOnly(2023, 3, 1), Salary = 1450m, Department = production, Position = carpenter },
            new Employee { FirstName = "Lina", LastName = "Awad", Email = "lina.awad@luminawoodworks.example", HireDate = new DateOnly(2024, 1, 15), Salary = 1280m, Department = production, Position = woodFinisher },
            new Employee { FirstName = "Sami", LastName = "Farah", Email = "sami.farah@luminawoodworks.example", HireDate = new DateOnly(2022, 9, 5), Salary = 1600m, Department = sales, Position = salesRep },
            new Employee { FirstName = "Rana", LastName = "Deeb", Email = "rana.deeb@luminawoodworks.example", HireDate = new DateOnly(2023, 6, 20), Salary = 1700m, Department = financeDept, Position = accountant },
        };
        db.Departments.AddRange(production, sales, financeDept);
        db.Positions.AddRange(carpenter, woodFinisher, salesRep, accountant);
        db.Employees.AddRange(employees);
        db.LeaveRequests.AddRange(
            new LeaveRequest { Employee = employees[1], Type = LeaveType.Annual, StartDate = new DateOnly(2026, 12, 21), EndDate = new DateOnly(2026, 12, 25), Reason = "Family visit" },
            new LeaveRequest { Employee = employees[2], Type = LeaveType.Sick, StartDate = new DateOnly(2026, 12, 8), EndDate = new DateOnly(2026, 12, 9) });

        await db.SaveChangesAsync();
    }
}
