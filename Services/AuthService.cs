using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using QosmicAccounts.Data;
using QosmicAccounts.Models.Entities;

namespace QosmicAccounts.Services;

public class AuthService
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _config;

    public AuthService(AppDbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

    public record LoginResult(bool Success, string? Token, string? Error, User? User);
    public record RegisterResult(bool Success, string? Error, User? User);
    public record PaginatedUsers(List<UserDto> Items, int TotalCount, int Page, int PageSize, int TotalPages);

    // ─── Auth ─────────────────────────────────────────────────────────

    public async Task<LoginResult> LoginAsync(string email, string password)
    {
        var user = await _db.Users
            .Include(u => u.Role).ThenInclude(r => r!.RolePermissions).ThenInclude(rp => rp.Permission)
            .FirstOrDefaultAsync(u => u.Email == email.ToLower());

        if (user == null || !BCrypt.Net.BCrypt.Verify(password, user.PasswordHash))
            return new(false, null, "Invalid email or password.", null);

        var token = GenerateJwtToken(user);
        return new(true, token, null, user);
    }

    public async Task<RegisterResult> RegisterAsync(string email, string password, string name, Guid roleId, Guid? parentFirmId)
    {
        if (await _db.Users.AnyAsync(u => u.Email == email.ToLower()))
            return new(false, "Email already in use.", null);

        // Prevent assigning system roles unless you're an admin (checked at controller level too)
        var role = await _db.Roles.FindAsync(roleId);
        if (role == null || !role.IsActive)
            return new(false, "Invalid role.", null);

        var user = new User
        {
            Email = email.ToLower(),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
            Name = name,
            RoleId = roleId,
            ParentFirmId = parentFirmId ?? Guid.Empty
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        return new(true, null, user);
    }

    public string GenerateJwtToken(User user)
    {
        var key = _config["Jwt:Key"] ?? "QosmicAccountsSecretKey2026!@#$%^&*()";
        var issuer = _config["Jwt:Issuer"] ?? "QosmicAccounts";

        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Name, user.Name),
            new Claim("FirmId", user.ParentFirmId?.ToString() ?? user.Id.ToString())
        };

        if (user.Role != null)
        {
            claims.Add(new Claim(ClaimTypes.Role, user.Role.Name));
            // Add each permission as a separate claim
            foreach (var rp in user.Role.RolePermissions)
                claims.Add(new Claim("perm", rp.Permission.Key));
        }

        if (user.EmployeeId.HasValue)
            claims.Add(new Claim("EmployeeId", user.EmployeeId.Value.ToString()));

        var keyObj = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
        var creds = new SigningCredentials(keyObj, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: issuer,
            claims: claims,
            expires: DateTime.UtcNow.AddDays(7),
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    // ─── User Management ──────────────────────────────────────────────

    public async Task<User?> GetByIdAsync(Guid id, Guid firmId)
    {
        return await _db.Users
            .Include(u => u.Role).ThenInclude(r => r!.RolePermissions).ThenInclude(rp => rp.Permission)
            .FirstOrDefaultAsync(u => u.Id == id && u.ParentFirmId == firmId);
    }

    public async Task<PaginatedUsers> GetUsersAsync(Guid firmId, int page = 1, string? search = null, int pageSize = 20)
    {
        var query = _db.Users
            .Include(u => u.Role).ThenInclude(r => r!.RolePermissions).ThenInclude(rp => rp.Permission)
            .Where(u => u.ParentFirmId == firmId);

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(u => u.Name.Contains(search) || u.Email.Contains(search));

        var total = await query.CountAsync();
        var items = await query
            .OrderBy(u => u.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PaginatedUsers(
            items.Select(u => new UserDto(u)).ToList(),
            total, page, pageSize, (int)Math.Ceiling(total / (double)pageSize)
        );
    }

    public async Task<bool> UpdateUserAsync(Guid id, Guid firmId, string? name, string? email, Guid? roleId)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id && u.ParentFirmId == firmId);
        if (user == null) return false;

        if (name != null) user.Name = name;
        if (email != null) user.Email = email.ToLower();
        if (roleId.HasValue)
        {
            var role = await _db.Roles.FindAsync(roleId.Value);
            if (role != null && role.IsActive) user.RoleId = roleId;
        }

        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteUserAsync(Guid id, Guid firmId)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id && u.ParentFirmId == firmId);
        if (user == null) return false;

        user.RoleId = null; // Detach role
        _db.Users.Remove(user);
        await _db.SaveChangesAsync();
        return true;
    }

    // ─── Role Management ───────────────────────────────────────────────

    public async Task<List<Role>> GetRolesAsync()
    {
        return await _db.Roles
            .Include(r => r.RolePermissions).ThenInclude(rp => rp.Permission)
            .Where(r => r.IsActive)
            .OrderBy(r => r.SortOrder)
            .ToListAsync();
    }

    public async Task<Role?> GetRoleAsync(Guid id)
    {
        return await _db.Roles
            .Include(r => r.RolePermissions).ThenInclude(rp => rp.Permission)
            .FirstOrDefaultAsync(r => r.Id == id && r.IsActive);
    }

    public async Task<Role> CreateRoleAsync(string name, string displayName, string? description, List<string> permissionKeys)
    {
        var role = new Role
        {
            Name = name,
            DisplayName = displayName,
            Description = description,
            SortOrder = 99
        };

        _db.Roles.Add(role);
        await _db.SaveChangesAsync();

        // Assign permissions
        var perms = await _db.Permissions.Where(p => permissionKeys.Contains(p.Key) && p.IsAssignable).ToListAsync();
        foreach (var p in perms)
            _db.RolePermissions.Add(new RolePermission { RoleId = role.Id, PermissionId = p.Id });

        await _db.SaveChangesAsync();
        return (await GetRoleAsync(role.Id))!;
    }

    public async Task<bool> UpdateRoleAsync(Guid id, string displayName, string? description, List<string> permissionKeys)
    {
        var role = await _db.Roles.Include(r => r.RolePermissions).FirstOrDefaultAsync(r => r.Id == id);
        if (role == null || !role.IsActive) return false;

        role.DisplayName = displayName;
        role.Description = description;

        // Replace permissions
        _db.RolePermissions.RemoveRange(role.RolePermissions);
        var perms = await _db.Permissions.Where(p => permissionKeys.Contains(p.Key) && p.IsAssignable).ToListAsync();
        foreach (var p in perms)
            _db.RolePermissions.Add(new RolePermission { RoleId = role.Id, PermissionId = p.Id });

        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteRoleAsync(Guid id)
    {
        var role = await _db.Roles.Include(r => r.Users).FirstOrDefaultAsync(r => r.Id == id);
        if (role == null) return false;
        if (role.IsSystem) return false;
        if (role.Users.Any()) return false; // Can't delete if users assigned

        role.IsActive = false;
        await _db.SaveChangesAsync();
        return true;
    }

    // ─── Permissions ──────────────────────────────────────────────────

    public async Task<List<Permission>> GetPermissionsAsync()
    {
        return await _db.Permissions
            .Where(p => p.IsAssignable)
            .OrderBy(p => p.Category).ThenBy(p => p.SortOrder)
            .ToListAsync();
    }

    // ─── Seed ─────────────────────────────────────────────────────────

    public static void SeedAdmin(AppDbContext db)
    {
        if (!db.Users.Any(u => u.Role != null && u.Role.Name == "Admin"))
        {
            var adminRole = db.Roles.FirstOrDefault(r => r.Name == "Admin");
            if (adminRole == null) return; // Roles not seeded yet

            db.Users.Add(new User
            {
                Email = "admin@qosmic.com",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin123!"),
                Name = "Admin",
                RoleId = adminRole.Id,
                ParentFirmId = adminRole.Id // Self-contained firm
            });
            db.SaveChanges();
        }
    }
}

public class UserDto
{
    public Guid Id { get; init; }
    public string Email { get; init; } = "";
    public string Name { get; init; } = "";
    public Guid? RoleId { get; init; }
    public string? RoleName { get; init; }
    public List<string> Permissions { get; init; } = new();
    public DateTime CreatedAt { get; init; }

    public UserDto() { }

    public UserDto(User user)
    {
        Id = user.Id;
        Email = user.Email;
        Name = user.Name;
        RoleId = user.RoleId;
        RoleName = user.Role?.DisplayName;
        Permissions = user.Role?.RolePermissions
            .Select(rp => rp.Permission.Key).ToList() ?? new();
        CreatedAt = user.CreatedAt;
    }
}

public class RoleDto
{
    public Guid Id { get; init; }
    public string Name { get; init; } = "";
    public string DisplayName { get; init; } = "";
    public string? Description { get; init; }
    public bool IsSystem { get; init; }
    public int SortOrder { get; init; }
    public List<string> Permissions { get; init; } = new();

    public RoleDto() { }

    public RoleDto(Role role)
    {
        Id = role.Id;
        Name = role.Name;
        DisplayName = role.DisplayName;
        Description = role.Description;
        IsSystem = role.IsSystem;
        SortOrder = role.SortOrder;
        Permissions = role.RolePermissions
            .Select(rp => rp.Permission.Key).ToList();
    }
}