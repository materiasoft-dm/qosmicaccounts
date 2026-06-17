using Microsoft.EntityFrameworkCore;
using QosmicAccounts.Data;
using QosmicAccounts.Models.Entities;

namespace QosmicAccounts.Services;

public class ReportService
{
    private readonly AppDbContext _db;

    public ReportService(AppDbContext db) => _db = db;

    /// <summary>
    /// Dashboard stats scoped by agent. If agentId is null, returns firm-wide stats.
    /// </summary>
    public async Task<DashboardStats> GetDashboardStatsAsync(Guid firmId, Guid? agentId = null)
    {
        var now = DateTime.UtcNow;
        var todayStart = now.Date;
        var monthStart = new DateTime(now.Year, now.Month, 1);
        var yearStart = new DateTime(now.Year, 1, 1);

        IQueryable<Payment> paymentQuery = _db.Payments.Where(p => p.FirmId == firmId);
        IQueryable<Invoice> invoiceQuery = _db.Invoices.Where(i => i.FirmId == firmId);

        // Agents only see their assigned clients' data
        if (agentId.HasValue)
        {
            var agentCustomerIds = await _db.Customers
                .Where(c => c.FirmId == firmId && c.AgentId == agentId.Value)
                .Select(c => c.Id)
                .ToListAsync();

            paymentQuery = paymentQuery.Where(p => agentCustomerIds.Contains(p.CustomerId));
            invoiceQuery = invoiceQuery.Where(i => agentCustomerIds.Contains(i.CustomerId));
        }

        var paymentsThisMonth = await paymentQuery.Where(p => p.CreatedAt >= monthStart).SumAsync(p => p.Amount);
        var paymentsToday = await paymentQuery.Where(p => p.CreatedAt >= todayStart).SumAsync(p => p.Amount);
        var paymentsYTD = await paymentQuery.Where(p => p.CreatedAt >= yearStart).SumAsync(p => p.Amount);

        var outstandingCount = await invoiceQuery.CountAsync(i => i.Status == "Sent" || i.Status == "Overdue");
        var outstandingTotal = await invoiceQuery.Where(i => i.Status == "Sent" || i.Status == "Overdue").SumAsync(i => i.Amount);

        var recentPayments = await paymentQuery
            .Include(p => p.Customer)
            .OrderByDescending(p => p.CreatedAt)
            .Take(5)
            .Select(p => new RecentPayment(p.Id, p.Amount, p.CreatedAt, p.Customer.Name, p.PaymentMethod))
            .ToListAsync();

        return new DashboardStats(
            paymentsToday, paymentsThisMonth, paymentsYTD,
            outstandingCount, outstandingTotal, recentPayments
        );
    }

    public record DashboardStats(
        decimal PaymentsToday,
        decimal PaymentsThisMonth,
        decimal PaymentsYTD,
        int OutstandingCount,
        decimal OutstandingTotal,
        List<RecentPayment> RecentPayments
    );

    public record RecentPayment(Guid Id, decimal Amount, DateTime CreatedAt, string CustomerName, string PaymentMethod);

    public async Task<List<RevenueByMonth>> GetRevenueByMonthAsync(Guid firmId, int year, Guid? agentId = null)
    {
        var start = new DateTime(year, 1, 1);
        var end = new DateTime(year, 12, 31, 23, 59, 59);

        IQueryable<Payment> query = _db.Payments
            .Where(p => p.FirmId == firmId && p.CreatedAt >= start && p.CreatedAt <= end);

        if (agentId.HasValue)
        {
            var agentCustomerIds = await _db.Customers
                .Where(c => c.FirmId == firmId && c.AgentId == agentId.Value)
                .Select(c => c.Id)
                .ToListAsync();
            query = query.Where(p => agentCustomerIds.Contains(p.CustomerId));
        }

        var payments = await query
            .GroupBy(p => p.CreatedAt.Month)
            .Select(g => new RevenueByMonth(g.Key, g.Sum(p => p.Amount)))
            .ToListAsync();

        return Enumerable.Range(1, 12)
            .Select(m => payments.FirstOrDefault(r => r.Month == m) ?? new RevenueByMonth(m, 0))
            .ToList();
    }

    public record RevenueByMonth(int Month, decimal Total);

    public async Task<List<AgingRow>> GetAgingReportAsync(Guid firmId, Guid? agentId = null)
    {
        IQueryable<Invoice> query = _db.Invoices
            .Where(i => i.FirmId == firmId && i.Status != "Paid" && i.Status != "Cancelled");

        if (agentId.HasValue)
        {
            var agentCustomerIds = await _db.Customers
                .Where(c => c.FirmId == firmId && c.AgentId == agentId.Value)
                .Select(c => c.Id)
                .ToListAsync();
            query = query.Where(i => agentCustomerIds.Contains(i.CustomerId));
        }

        var now = DateTime.UtcNow;
        var invoices = await query.Include(i => i.Customer).ToListAsync();

        return invoices.Select(i =>
        {
            var days = (now - i.DueDate).Days;
            string bucket;
            if (days <= 0) bucket = "Current";
            else if (days <= 30) bucket = "1-30";
            else if (days <= 60) bucket = "31-60";
            else if (days <= 90) bucket = "61-90";
            else bucket = "90+";

            return new AgingRow(
                i.Customer.Id,
                i.Customer.Name,
                i.InvoiceNumber,
                i.Amount,
                i.DueDate,
                days,
                bucket
            );
        }).ToList();
    }

    public record AgingRow(
        Guid CustomerId,
        string CustomerName,
        string InvoiceNumber,
        decimal Amount,
        DateTime DueDate,
        int DaysPastDue,
        string Bucket
    );

    public async Task<List<OutstandingInvoice>> GetOutstandingInvoicesAsync(Guid firmId, Guid? agentId = null)
    {
        IQueryable<Invoice> query = _db.Invoices
            .Where(i => i.FirmId == firmId && (i.Status == "Sent" || i.Status == "Overdue"));

        if (agentId.HasValue)
        {
            var agentCustomerIds = await _db.Customers
                .Where(c => c.FirmId == firmId && c.AgentId == agentId.Value)
                .Select(c => c.Id)
                .ToListAsync();
            query = query.Where(i => agentCustomerIds.Contains(i.CustomerId));
        }

        return await query
            .Include(i => i.Customer)
            .OrderBy(i => i.DueDate)
            .Select(i => new OutstandingInvoice(
                i.Id,
                i.InvoiceNumber,
                i.Customer.Name,
                i.Amount,
                i.DueDate,
                i.Status
            ))
            .ToListAsync();
    }

    public record OutstandingInvoice(
        Guid Id,
        string InvoiceNumber,
        string CustomerName,
        decimal Amount,
        DateTime DueDate,
        string Status
    );
}