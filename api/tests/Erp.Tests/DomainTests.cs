using Erp.Api.Modules.Finance;
using Erp.Api.Modules.Hr;
using Erp.Api.Modules.Inventory;
using Xunit;

namespace Erp.Tests;

public class LeaveRequestTests
{
    [Fact]
    public void Approve_moves_pending_to_approved()
    {
        var leave = new LeaveRequest { Type = LeaveType.Annual, StartDate = new DateOnly(2026, 12, 21), EndDate = new DateOnly(2026, 12, 25) };
        leave.Approve();
        Assert.Equal(LeaveStatus.Approved, leave.Status);
    }

    [Fact]
    public void Approve_twice_throws()
    {
        var leave = new LeaveRequest();
        leave.Approve();
        Assert.Throws<InvalidOperationException>(() => leave.Approve());
    }

    [Fact]
    public void Reject_moves_pending_to_rejected()
    {
        var leave = new LeaveRequest();
        leave.Reject();
        Assert.Equal(LeaveStatus.Rejected, leave.Status);
    }
}

public class StockLevelTests
{
    [Fact]
    public void Movement_increases_quantity()
    {
        var level = new StockLevel { Quantity = 3 };
        level.ApplyMovement(5);
        Assert.Equal(8, level.Quantity);
    }

    [Fact]
    public void Movement_below_zero_throws()
    {
        var level = new StockLevel { Quantity = 2 };
        Assert.Throws<InvalidOperationException>(() => level.ApplyMovement(-3));
    }
}

public class InvoiceTests
{
    [Fact]
    public void Totals_and_balance_follow_lines_and_payments()
    {
        var invoice = new Invoice();
        invoice.Lines.Add(new InvoiceLine { Quantity = 12, UnitPrice = 65m });
        invoice.Lines.Add(new InvoiceLine { Quantity = 2, UnitPrice = 340m });
        invoice.Payments.Add(new Payment { Amount = 500m });
        Assert.Equal(1460m, invoice.Total);
        Assert.Equal(500m, invoice.Paid);
        Assert.Equal(960m, invoice.Balance);
    }
}

public class JournalEntryTests
{
    [Fact]
    public void Balanced_when_debits_equal_credits()
    {
        var entry = new JournalEntry();
        entry.Lines.Add(new JournalLine { Debit = 100m, Credit = 0 });
        entry.Lines.Add(new JournalLine { Debit = 0, Credit = 100m });
        Assert.True(entry.IsBalanced);
    }

    [Fact]
    public void Unbalanced_when_debits_differ_from_credits()
    {
        var entry = new JournalEntry();
        entry.Lines.Add(new JournalLine { Debit = 100m, Credit = 0 });
        Assert.False(entry.IsBalanced);
    }
}

public class PurchaseOrderTests
{
    [Fact]
    public void Total_sums_line_costs()
    {
        var po = new PurchaseOrder();
        po.Lines.Add(new PurchaseOrderLine { Quantity = 5, UnitCost = 210m });
        po.Lines.Add(new PurchaseOrderLine { Quantity = 3, UnitCost = 40m });
        Assert.Equal(1170m, po.Total);
    }
}
