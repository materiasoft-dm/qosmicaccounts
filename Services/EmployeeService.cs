using Microsoft.EntityFrameworkCore;
using QosmicAccounts.Data;
using QosmicAccounts.Models.Entities;

namespace QosmicAccounts.Services;

public class EmployeeService
{
    private readonly AppDbContext _db;

    public EmployeeService(AppDbContext db) => _db = db;

    public record PaginatedResult<T>(List<T> Items, int TotalCount, int Page, int PageSize, int TotalPages);

    public record EmployeeListItem(
        Guid Id, string Name, string Email, string Position, string Department,
        string? ReportsToName, int ClientCount
    );

    public async Task<PaginatedResult<EmployeeListItem>> GetAllWithClientCountsAsync(
        int page = 1, string? search = null, string? department = null, string? position = null, int pageSize = 50)
    {
        var query = _db.Employees.Where(e => e.IsActive);

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(e => e.Name.Contains(search) || e.Email.Contains(search));

        if (!string.IsNullOrWhiteSpace(department))
            query = query.Where(e => e.Department == department);

        if (!string.IsNullOrWhiteSpace(position))
            query = query.Where(e => e.Position == position);

        var total = await query.CountAsync();

        var items = await query
            .OrderBy(e => e.Position == "CEO/GM" ? 0 : e.Position == "General Manager" ? 1 : e.Position == "Secretary" ? 2 : e.Position == "HR" ? 3 : 4)
            .ThenBy(e => e.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(e => new EmployeeListItem(
                e.Id,
                e.Name,
                e.Email,
                e.Position,
                e.Department,
                e.ReportsTo != null ? e.ReportsTo.Name : null,
                _db.Customers.Count(c => c.AgentId == e.Id && !c.IsArchived)
            ))
            .ToListAsync();

        return new(items, total, page, pageSize, (int)Math.Ceiling(total / (double)pageSize));
    }

    public async Task<PaginatedResult<Employee>> GetAllAsync(
        int page = 1, string? search = null, string? department = null, string? position = null, int pageSize = 50)
    {
        var query = _db.Employees.Where(e => e.IsActive);

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(e => e.Name.Contains(search) || e.Email.Contains(search));

        if (!string.IsNullOrWhiteSpace(department))
            query = query.Where(e => e.Department == department);

        if (!string.IsNullOrWhiteSpace(position))
            query = query.Where(e => e.Position == position);

        var total = await query.CountAsync();
        var items = await query
            .OrderBy(e => e.Position == "CEO/GM" ? 0 : e.Position == "General Manager" ? 1 : e.Position == "Secretary" ? 2 : e.Position == "HR" ? 3 : 4)
            .ThenBy(e => e.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Include(e => e.ReportsTo)
            .ToListAsync();

        return new(items, total, page, pageSize, (int)Math.Ceiling(total / (double)pageSize));
    }

    public async Task<Employee?> GetByIdAsync(Guid id)
        => await _db.Employees.Include(e => e.ReportsTo).Include(e => e.DirectReports).FirstOrDefaultAsync(e => e.Id == id);

    public async Task<List<string>> GetDepartmentsAsync()
        => await _db.Employees.Where(e => e.IsActive).Select(e => e.Department).Distinct().OrderBy(d => d).ToListAsync();

    public async Task<Employee> CreateAsync(Employee employee)
    {
        employee.Id = Guid.NewGuid();
        employee.CreatedAt = DateTime.UtcNow;
        _db.Employees.Add(employee);
        await _db.SaveChangesAsync();
        return employee;
    }

    public async Task<bool> UpdateAsync(Employee employee)
    {
        var existing = await _db.Employees.FindAsync(employee.Id);
        if (existing == null) return false;

        existing.Name = employee.Name;
        existing.Email = employee.Email;
        existing.Phone = employee.Phone;
        existing.Position = employee.Position;
        existing.Department = employee.Department;
        existing.ReportsToId = employee.ReportsToId;
        existing.Address = employee.Address;
        existing.HireDate = employee.HireDate;
        existing.IsActive = employee.IsActive;

        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var employee = await _db.Employees.FindAsync(id);
        if (employee == null) return false;

        employee.IsActive = false;
        await _db.SaveChangesAsync();
        return true;
    }
}