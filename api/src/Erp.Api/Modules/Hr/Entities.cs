namespace Erp.Api.Modules.Hr;

public class Department
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public List<Position> Positions { get; set; } = new();
    public List<Employee> Employees { get; set; } = new();
}

public class Position
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = "";
    public Guid DepartmentId { get; set; }
    public Department? Department { get; set; }
    public List<Employee> Employees { get; set; } = new();
}

public class Employee
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string Email { get; set; } = "";
    public DateOnly HireDate { get; set; }
    public decimal Salary { get; set; }
    public Guid DepartmentId { get; set; }
    public Department? Department { get; set; }
    public Guid PositionId { get; set; }
    public Position? Position { get; set; }
    public List<LeaveRequest> LeaveRequests { get; set; } = new();
}

public enum LeaveStatus { Pending, Approved, Rejected }
public enum LeaveType { Annual, Sick, Unpaid }

public class LeaveRequest
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid EmployeeId { get; set; }
    public Employee? Employee { get; set; }
    public LeaveType Type { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public LeaveStatus Status { get; set; } = LeaveStatus.Pending;
    public string? Reason { get; set; }

    public void Approve()
    {
        if (Status != LeaveStatus.Pending)
            throw new InvalidOperationException("Only a pending leave request can be approved");
        Status = LeaveStatus.Approved;
    }

    public void Reject()
    {
        if (Status != LeaveStatus.Pending)
            throw new InvalidOperationException("Only a pending leave request can be rejected");
        Status = LeaveStatus.Rejected;
    }
}
