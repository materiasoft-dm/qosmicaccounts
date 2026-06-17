using Microsoft.EntityFrameworkCore;
using QosmicAccounts.Data;
using QosmicAccounts.Models.Entities;

namespace QosmicAccounts.Services;

public class CustomerService
{
    private readonly AppDbContext _db;

    public CustomerService(AppDbContext db) => _db = db;

    public record PaginatedResult<T>(List<T> Items, int TotalCount, int Page, int PageSize, int TotalPages);

    /// <summary>
    /// Get customers scoped to a firm or specific agent.
    /// If agentId is provided, only that agent's assigned clients are returned.
    /// </summary>
    public async Task<PaginatedResult<Customer>> GetAllAsync(
        Guid firmId, int page = 1, string? search = null, string? status = null,
        Guid? agentId = null, int pageSize = 20)
    {
        var query = _db.Customers.Where(c => c.FirmId == firmId);

        // Agent-scoped: agents see only their own clients
        if (agentId.HasValue)
            query = query.Where(c => c.AgentId == agentId.Value);

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(c => c.Name.Contains(search) || c.Email.Contains(search));

        if (status == "archived")
            query = query.Where(c => c.IsArchived);
        else if (status == "has-outstanding")
            query = query.Where(c => c.Invoices.Any(i => i.Status == "Sent" || i.Status == "Overdue"));
        else
            query = query.Where(c => !c.IsArchived);

        var total = await query.CountAsync();
        var items = await query
            .Include(c => c.Agent)
            .OrderBy(c => c.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new(items, total, page, pageSize, (int)Math.Ceiling(total / (double)pageSize));
    }

    public async Task<Customer?> GetByIdAsync(Guid id, Guid firmId, Guid? agentId = null)
    {
        var query = _db.Customers.Where(c => c.Id == id && c.FirmId == firmId);
        if (agentId.HasValue)
            query = query.Where(c => c.AgentId == agentId.Value);

        return await query.Include(c => c.Agent).FirstOrDefaultAsync(c => c.Id == id);
    }

    /// <summary>
    /// Get customers by AgentId (for employee detail page showing assigned clients)
    /// </summary>
    public async Task<List<Customer>> GetByAgentIdAsync(Guid agentId)
    {
        return await _db.Customers
            .Where(c => c.AgentId == agentId && !c.IsArchived)
            .OrderBy(c => c.Name)
            .ToListAsync();
    }

    public async Task<int> GetClientCountByAgentIdAsync(Guid agentId)
    {
        return await _db.Customers
            .CountAsync(c => c.AgentId == agentId && !c.IsArchived);
    }

    public async Task<Customer> CreateAsync(Customer customer)
    {
        _db.Customers.Add(customer);
        await _db.SaveChangesAsync();
        return customer;
    }

    public async Task<bool> UpdateAsync(Customer customer, Guid firmId)
    {
        var existing = await _db.Customers.FirstOrDefaultAsync(c => c.Id == customer.Id && c.FirmId == firmId);
        if (existing == null) return false;

        existing.Name = customer.Name;
        existing.Email = customer.Email;
        existing.Phone = customer.Phone;
        existing.Address = customer.Address;
        existing.AgentId = customer.AgentId;

        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> ArchiveAsync(Guid id, Guid firmId)
    {
        var customer = await _db.Customers.FirstOrDefaultAsync(c => c.Id == id && c.FirmId == firmId);
        if (customer == null) return false;

        customer.IsArchived = true;
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<decimal> GetOutstandingBalanceAsync(Guid customerId)
    {
        var invoices = await _db.Invoices
            .Where(i => i.CustomerId == customerId && i.Status != "Paid" && i.Status != "Cancelled")
            .Select(i => i.Amount)
            .ToListAsync();

        var payments = await _db.Payments
            .Where(p => p.CustomerId == customerId)
            .Select(p => p.Amount)
            .ToListAsync();

        return invoices.Sum() - payments.Sum();
    }
}