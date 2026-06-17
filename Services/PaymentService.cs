using Microsoft.EntityFrameworkCore;
using QosmicAccounts.Data;
using QosmicAccounts.Models.Entities;

namespace QosmicAccounts.Services;

public class PaymentService
{
    private readonly AppDbContext _db;

    public PaymentService(AppDbContext db) => _db = db;

    public record PaginatedResult<T>(List<T> Items, int TotalCount, int Page, int PageSize, int TotalPages);

    public async Task<PaginatedResult<Payment>> GetAllAsync(
        Guid firmId, int page = 1, Guid? customerId = null,
        DateTime? from = null, DateTime? to = null, string? method = null, Guid? agentId = null, int pageSize = 20)
    {
        IQueryable<Payment> query = _db.Payments.Where(p => p.FirmId == firmId);

        // Agents see only their assigned clients' payments
        if (agentId.HasValue)
        {
            var agentCustomerIds = await _db.Customers
                .Where(c => c.FirmId == firmId && c.AgentId == agentId.Value)
                .Select(c => c.Id)
                .ToListAsync();
            query = query.Where(p => agentCustomerIds.Contains(p.CustomerId));
        }

        if (customerId.HasValue)
            query = query.Where(p => p.CustomerId == customerId.Value);

        if (from.HasValue)
            query = query.Where(p => p.CreatedAt >= from.Value);

        if (to.HasValue)
            query = query.Where(p => p.CreatedAt <= to.Value);

        if (!string.IsNullOrWhiteSpace(method))
            query = query.Where(p => p.PaymentMethod == method);

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(p => p.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Include(p => p.Customer).ThenInclude(c => c.Agent)
            .Include(p => p.Invoice)
            .Include(p => p.RecordedBy)
            .ToListAsync();

        return new(items, total, page, pageSize, (int)Math.Ceiling(total / (double)pageSize));
    }

    public async Task<Payment?> GetByIdAsync(Guid id, Guid firmId, Guid? agentId = null)
    {
        var query = _db.Payments.Where(p => p.Id == id && p.FirmId == firmId);
        if (agentId.HasValue)
        {
            var agentCustomerIds = await _db.Customers
                .Where(c => c.FirmId == firmId && c.AgentId == agentId.Value)
                .Select(c => c.Id)
                .ToListAsync();
            query = query.Where(p => agentCustomerIds.Contains(p.CustomerId));
        }
        return await query.Include(p => p.Customer).ThenInclude(c => c.Agent).Include(p => p.Invoice).Include(p => p.RecordedBy).FirstOrDefaultAsync(p => p.Id == id);
    }

    public async Task<Payment> CreateAsync(Payment payment)
    {
        payment.Id = Guid.NewGuid();
        payment.CreatedAt = DateTime.UtcNow;
        _db.Payments.Add(payment);
        await _db.SaveChangesAsync();

        if (payment.InvoiceId.HasValue)
            await UpdateInvoiceStatusIfPaidAsync(payment.InvoiceId.Value);

        return payment;
    }

    private async Task UpdateInvoiceStatusIfPaidAsync(Guid invoiceId)
    {
        var invoice = await _db.Invoices.Include(i => i.Payments).FirstOrDefaultAsync(i => i.Id == invoiceId);
        if (invoice == null) return;
        var totalPaid = invoice.Payments.Sum(p => p.Amount);
        if (totalPaid >= invoice.Amount)
        {
            invoice.Status = "Paid";
            invoice.PaidAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
        }
    }

    public async Task<bool> DeleteAsync(Guid id, Guid firmId)
    {
        var payment = await _db.Payments.FirstOrDefaultAsync(p => p.Id == id && p.FirmId == firmId);
        if (payment == null) return false;
        _db.Payments.Remove(payment);
        await _db.SaveChangesAsync();
        return true;
    }
}