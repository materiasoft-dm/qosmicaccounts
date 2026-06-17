using Microsoft.EntityFrameworkCore;
using QosmicAccounts.Data;
using QosmicAccounts.Models.Entities;

namespace QosmicAccounts.Services;

public class InvoiceService
{
    private readonly AppDbContext _db;

    public InvoiceService(AppDbContext db) => _db = db;

    public record PaginatedResult<T>(List<T> Items, int TotalCount, int Page, int PageSize, int TotalPages);

    public async Task<PaginatedResult<Invoice>> GetAllAsync(
        Guid firmId, int page = 1, string? status = null, Guid? customerId = null,
        DateTime? from = null, DateTime? to = null, Guid? agentId = null, int pageSize = 20)
    {
        // Agents see only their assigned clients' invoices
        IQueryable<Invoice> query = _db.Invoices.Where(i => i.FirmId == firmId);

        if (agentId.HasValue)
        {
            var agentCustomerIds = await _db.Customers
                .Where(c => c.FirmId == firmId && c.AgentId == agentId.Value)
                .Select(c => c.Id)
                .ToListAsync();
            query = query.Where(i => agentCustomerIds.Contains(i.CustomerId));
        }

        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(i => i.Status == status);

        if (customerId.HasValue)
            query = query.Where(i => i.CustomerId == customerId.Value);

        if (from.HasValue)
            query = query.Where(i => i.CreatedAt >= from.Value);

        if (to.HasValue)
            query = query.Where(i => i.CreatedAt <= to.Value);

        // Auto-update overdue
        var overdue = await query.Where(i => i.Status == "Sent" && i.DueDate < DateTime.UtcNow).ToListAsync();
        foreach (var inv in overdue) inv.Status = "Overdue";
        if (overdue.Any()) await _db.SaveChangesAsync();

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(i => i.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Include(i => i.Customer).ThenInclude(c => c.Agent)
            .ToListAsync();

        return new(items, total, page, pageSize, (int)Math.Ceiling(total / (double)pageSize));
    }

    public async Task<Invoice?> GetByIdAsync(Guid id, Guid firmId, Guid? agentId = null)
    {
        var query = _db.Invoices.Where(i => i.Id == id && i.FirmId == firmId);
        if (agentId.HasValue)
        {
            var agentCustomerIds = await _db.Customers
                .Where(c => c.FirmId == firmId && c.AgentId == agentId.Value)
                .Select(c => c.Id)
                .ToListAsync();
            query = query.Where(i => agentCustomerIds.Contains(i.CustomerId));
        }
        return await query.Include(i => i.Customer).ThenInclude(c => c.Agent).Include(i => i.Payments).FirstOrDefaultAsync(i => i.Id == id);
    }

    public async Task<string> GenerateInvoiceNumberAsync(Guid firmId)
    {
        var year = DateTime.UtcNow.Year;
        var prefix = $"INV-{year}-";

        var lastInvoice = await _db.Invoices
            .Where(i => i.FirmId == firmId && i.InvoiceNumber.StartsWith(prefix))
            .OrderByDescending(i => i.InvoiceNumber)
            .FirstOrDefaultAsync();

        int nextSeq = 1;
        if (lastInvoice != null && int.TryParse(lastInvoice.InvoiceNumber.Replace(prefix, ""), out var lastSeq))
            nextSeq = lastSeq + 1;

        return $"{prefix}{nextSeq:D4}";
    }

    public async Task<Invoice> CreateAsync(Invoice invoice)
    {
        invoice.InvoiceNumber = await GenerateInvoiceNumberAsync(invoice.FirmId);
        invoice.Status = "Draft";
        _db.Invoices.Add(invoice);
        await _db.SaveChangesAsync();
        return invoice;
    }

    public async Task<bool> UpdateAsync(Invoice invoice, Guid firmId)
    {
        var existing = await _db.Invoices.FirstOrDefaultAsync(i => i.Id == invoice.Id && i.FirmId == firmId);
        if (existing == null) return false;
        existing.Description = invoice.Description;
        existing.Amount = invoice.Amount;
        existing.DueDate = invoice.DueDate;
        existing.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> UpdateStatusAsync(Guid id, string status, Guid firmId)
    {
        var invoice = await _db.Invoices.FirstOrDefaultAsync(i => i.Id == id && i.FirmId == firmId);
        if (invoice == null) return false;
        invoice.Status = status;
        invoice.UpdatedAt = DateTime.UtcNow;
        if (status == "Sent") invoice.SentAt = DateTime.UtcNow;
        if (status == "Paid") invoice.PaidAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(Guid id, Guid firmId)
    {
        var invoice = await _db.Invoices.FirstOrDefaultAsync(i => i.Id == id && i.FirmId == firmId);
        if (invoice == null || invoice.Status == "Paid") return false;
        _db.Invoices.Remove(invoice);
        await _db.SaveChangesAsync();
        return true;
    }
}