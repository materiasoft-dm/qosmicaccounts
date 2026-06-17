using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QosmicAccounts.Models.Entities;
using QosmicAccounts.Services;

namespace QosmicAccounts.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly AuthService _auth;

    public AuthController(AuthService auth) => _auth = auth;

    private Guid FirmId => Guid.Parse(User.FindFirstValue("FirmId")!);
    private Guid UserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest req)
    {
        var result = await _auth.LoginAsync(req.Email, req.Password);
        if (!result.Success) return Unauthorized(new { error = result.Error });

        return Ok(new
        {
            token = result.Token,
            user = new UserDto(result.User!)
        });
    }

    [HttpPost("register")]
    [Authorize(Policy = "Users.Create")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest req)
    {
        var result = await _auth.RegisterAsync(req.Email, req.Password, req.Name, req.RoleId, FirmId);
        if (!result.Success) return BadRequest(new { error = result.Error });

        return Created($"/api/auth/users/{result.User!.Id}", new UserDto(result.User));
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> Me()
    {
        var user = await _auth.GetByIdAsync(UserId, FirmId);
        if (user == null) return NotFound();
        return Ok(new UserDto(user));
    }

    // ─── User Management ───────────────────────────────────────────────

    [HttpGet("users")]
    [Authorize(Policy = "Users.View")]
    public async Task<IActionResult> GetUsers([FromQuery] int page = 1, [FromQuery] string? search = null)
    {
        var result = await _auth.GetUsersAsync(FirmId, page, search);
        return Ok(result);
    }

    [HttpGet("users/{id}")]
    [Authorize(Policy = "Users.View")]
    public async Task<IActionResult> GetUser(Guid id)
    {
        var user = await _auth.GetByIdAsync(id, FirmId);
        if (user == null) return NotFound();
        return Ok(new UserDto(user));
    }

    [HttpPut("users/{id}")]
    [Authorize(Policy = "Users.Edit")]
    public async Task<IActionResult> UpdateUser(Guid id, [FromBody] UpdateUserRequest req)
    {
        var ok = await _auth.UpdateUserAsync(id, FirmId, req.Name, req.Email, req.RoleId);
        if (!ok) return NotFound();
        return Ok();
    }

    [HttpDelete("users/{id}")]
    [Authorize(Policy = "Users.Delete")]
    public async Task<IActionResult> DeleteUser(Guid id)
    {
        if (id == UserId) return BadRequest(new { error = "Cannot delete your own account." });
        var ok = await _auth.DeleteUserAsync(id, FirmId);
        if (!ok) return NotFound();
        return NoContent();
    }

    // ─── Role Management ───────────────────────────────────────────────

    [HttpGet("roles")]
    [Authorize(Policy = "Roles.View")]
    public async Task<IActionResult> GetRoles()
    {
        var roles = await _auth.GetRolesAsync();
        return Ok(roles);
    }

    [HttpGet("roles/{id}")]
    [Authorize(Policy = "Roles.View")]
    public async Task<IActionResult> GetRole(Guid id)
    {
        var role = await _auth.GetRoleAsync(id);
        if (role == null) return NotFound();
        return Ok(role);
    }

    [HttpPost("roles")]
    [Authorize(Policy = "Roles.Create")]
    public async Task<IActionResult> CreateRole([FromBody] CreateRoleRequest req)
    {
        var role = await _auth.CreateRoleAsync(req.Name, req.DisplayName, req.Description, req.PermissionKeys);
        return Created($"/api/auth/roles/{role.Id}", new RoleDto(role));
    }

    [HttpPut("roles/{id}")]
    [Authorize(Policy = "Roles.Edit")]
    public async Task<IActionResult> UpdateRole(Guid id, [FromBody] UpdateRoleRequest req)
    {
        var ok = await _auth.UpdateRoleAsync(id, req.DisplayName, req.Description, req.PermissionKeys);
        if (!ok) return NotFound();
        return Ok();
    }

    [HttpDelete("roles/{id}")]
    [Authorize(Policy = "Roles.Delete")]
    public async Task<IActionResult> DeleteRole(Guid id)
    {
        var ok = await _auth.DeleteRoleAsync(id);
        if (!ok) return BadRequest(new { error = "Cannot delete a system role or a role with assigned users." });
        return NoContent();
    }

    // ─── Permissions ───────────────────────────────────────────────────

    [HttpGet("permissions")]
    [Authorize(Policy = "Roles.View")]
    public async Task<IActionResult> GetPermissions()
    {
        var perms = await _auth.GetPermissionsAsync();
        return Ok(perms);
    }
}

// ─── DTOs ────────────────────────────────────────────────────────────────────

public record LoginRequest(string Email, string Password);
public record RegisterRequest(string Email, string Password, string Name, Guid RoleId);
public record UpdateUserRequest(string? Name, string? Email, Guid? RoleId);
public record CreateRoleRequest(string Name, string DisplayName, string? Description, List<string> PermissionKeys);
public record UpdateRoleRequest(string DisplayName, string? Description, List<string> PermissionKeys);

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