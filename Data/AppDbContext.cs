using Microsoft.EntityFrameworkCore;
using QosmicAccounts.Models.Entities;

namespace QosmicAccounts.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // RolePermission join table
        modelBuilder.Entity<RolePermission>(e =>
        {
            e.HasKey(rp => new { rp.RoleId, rp.PermissionId });

            e.HasOne(rp => rp.Role)
                .WithMany(r => r.RolePermissions)
                .HasForeignKey(rp => rp.RoleId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(rp => rp.Permission)
                .WithMany(p => p.RolePermissions)
                .HasForeignKey(rp => rp.PermissionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // User
        modelBuilder.Entity<User>(e =>
        {
            e.HasIndex(u => u.Email).IsUnique();
            e.HasOne(u => u.ParentFirm).WithMany(u => u.SubAccounts).HasForeignKey(u => u.ParentFirmId);
            e.HasOne(u => u.Employee).WithOne().HasForeignKey<User>(u => u.EmployeeId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne(u => u.Role).WithMany(r => r.Users).HasForeignKey(u => u.RoleId).OnDelete(DeleteBehavior.SetNull);
        });

        // Customer
        modelBuilder.Entity<Customer>(e =>
        {
            e.HasOne(c => c.Firm).WithMany(u => u.Customers).HasForeignKey(c => c.FirmId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(c => c.Agent).WithMany().HasForeignKey(c => c.AgentId).OnDelete(DeleteBehavior.SetNull);
            e.HasIndex(c => new { c.FirmId, c.Name });
            e.HasIndex(c => c.AgentId);
        });

        // Invoice
        modelBuilder.Entity<Invoice>(e =>
        {
            e.HasOne(i => i.Firm).WithMany(u => u.Invoices).HasForeignKey(i => i.FirmId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(i => i.Customer).WithMany(c => c.Invoices).HasForeignKey(i => i.CustomerId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(i => new { i.FirmId, i.InvoiceNumber }).IsUnique();
        });

        // Payment
        modelBuilder.Entity<Payment>(e =>
        {
            e.HasOne(p => p.Firm).WithMany(u => u.Payments).HasForeignKey(p => p.FirmId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(p => p.Invoice).WithMany(i => i.Payments).HasForeignKey(p => p.InvoiceId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne(p => p.Customer).WithMany(c => c.Payments).HasForeignKey(p => p.CustomerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(p => p.RecordedBy).WithMany().HasForeignKey(p => p.RecordedByUserId).OnDelete(DeleteBehavior.Restrict);
        });

        // Employee
        modelBuilder.Entity<Employee>(e =>
        {
            e.HasOne(emp => emp.ReportsTo).WithMany(emp => emp.DirectReports).HasForeignKey(emp => emp.ReportsToId).OnDelete(DeleteBehavior.SetNull);
            e.HasIndex(emp => emp.Email).IsUnique();
            e.HasIndex(emp => emp.Department);
        });

        // Seed permissions
        SeedPermissions(modelBuilder);
        // Seed roles with default permissions
        SeedRoles(modelBuilder);
    }

    private static void SeedPermissions(ModelBuilder modelBuilder)
    {
        var permissions = new List<Permission>
        {
            // Dashboard
            new() { Id = Guid.Parse("10000000-0000-0000-0000-000000000001"), Key = "dashboard.view",     Name = "View Dashboard",          Description = "View dashboard and stats",             Category = "Dashboard",  SortOrder = 1,  IsAssignable = true },
            // Customers
            new() { Id = Guid.Parse("20000000-0000-0000-0000-000000000001"), Key = "customers.view",     Name = "View Customers",          Description = "View customer list and details",       Category = "Customers",  SortOrder = 1,  IsAssignable = true },
            new() { Id = Guid.Parse("20000000-0000-0000-0000-000000000002"), Key = "customers.create",   Name = "Create Customers",        Description = "Add new customers",                    Category = "Customers",  SortOrder = 2,  IsAssignable = true },
            new() { Id = Guid.Parse("20000000-0000-0000-0000-000000000003"), Key = "customers.edit",     Name = "Edit Customers",          Description = "Edit existing customer details",         Category = "Customers",  SortOrder = 3,  IsAssignable = true },
            new() { Id = Guid.Parse("20000000-0000-0000-0000-000000000004"), Key = "customers.delete",   Name = "Delete Customers",        Description = "Archive/delete customers",               Category = "Customers",  SortOrder = 4,  IsAssignable = true },
            // Invoices
            new() { Id = Guid.Parse("30000000-0000-0000-0000-000000000001"), Key = "invoices.view",      Name = "View Invoices",           Description = "View invoice list and details",         Category = "Invoices",   SortOrder = 1,  IsAssignable = true },
            new() { Id = Guid.Parse("30000000-0000-0000-0000-000000000002"), Key = "invoices.create",    Name = "Create Invoices",         Description = "Create new invoices",                  Category = "Invoices",   SortOrder = 2,  IsAssignable = true },
            new() { Id = Guid.Parse("30000000-0000-0000-0000-000000000003"), Key = "invoices.edit",      Name = "Edit Invoices",            Description = "Edit invoice details",                 Category = "Invoices",   SortOrder = 3,  IsAssignable = true },
            new() { Id = Guid.Parse("30000000-0000-0000-0000-000000000004"), Key = "invoices.delete",    Name = "Delete Invoices",         Description = "Delete invoices (if not paid)",        Category = "Invoices",   SortOrder = 4,  IsAssignable = true },
            new() { Id = Guid.Parse("30000000-0000-0000-0000-000000000005"), Key = "invoices.send",      Name = "Send Invoices",           Description = "Mark invoices as sent",                Category = "Invoices",   SortOrder = 5,  IsAssignable = true },
            // Payments
            new() { Id = Guid.Parse("40000000-0000-0000-0000-000000000001"), Key = "payments.view",      Name = "View Payments",           Description = "View payment history",                 Category = "Payments",   SortOrder = 1,  IsAssignable = true },
            new() { Id = Guid.Parse("40000000-0000-0000-0000-000000000002"), Key = "payments.create",    Name = "Record Payments",         Description = "Record manual payments",               Category = "Payments",   SortOrder = 2,  IsAssignable = true },
            new() { Id = Guid.Parse("40000000-0000-0000-0000-000000000003"), Key = "payments.delete",    Name = "Delete Payments",         Description = "Delete recorded payments",             Category = "Payments",   SortOrder = 3,  IsAssignable = true },
            new() { Id = Guid.Parse("40000000-0000-0000-0000-000000000004"), Key = "payments.stripe",     Name = "Process Stripe Payments", Description = "Create and manage Stripe payments",     Category = "Payments",   SortOrder = 4,  IsAssignable = true },
            // Reports
            new() { Id = Guid.Parse("50000000-0000-0000-0000-000000000001"), Key = "reports.view",       Name = "View Reports",            Description = "Access all reports",                   Category = "Reports",    SortOrder = 1,  IsAssignable = true },
            // Employees
            new() { Id = Guid.Parse("60000000-0000-0000-0000-000000000001"), Key = "employees.view",     Name = "View Employees",          Description = "View employee directory",              Category = "Employees",  SortOrder = 1,  IsAssignable = true },
            new() { Id = Guid.Parse("60000000-0000-0000-0000-000000000002"), Key = "employees.create",   Name = "Create Employees",        Description = "Add new employees",                    Category = "Employees",  SortOrder = 2,  IsAssignable = true },
            new() { Id = Guid.Parse("60000000-0000-0000-0000-000000000003"), Key = "employees.edit",     Name = "Edit Employees",          Description = "Edit employee details",                Category = "Employees",  SortOrder = 3,  IsAssignable = true },
            new() { Id = Guid.Parse("60000000-0000-0000-0000-000000000004"), Key = "employees.delete",   Name = "Delete Employees",        Description = "Deactivate employees",                  Category = "Employees",  SortOrder = 4,  IsAssignable = true },
            // Settings / User Management
            new() { Id = Guid.Parse("70000000-0000-0000-0000-000000000001"), Key = "settings.view",      Name = "View Settings",           Description = "Access settings page",                  Category = "Settings",   SortOrder = 1,  IsAssignable = true },
            new() { Id = Guid.Parse("70000000-0000-0000-0000-000000000002"), Key = "users.view",         Name = "View Users",              Description = "View user list",                       Category = "Settings",   SortOrder = 2,  IsAssignable = true },
            new() { Id = Guid.Parse("70000000-0000-0000-0000-000000000003"), Key = "users.create",       Name = "Create Users",            Description = "Create new users",                     Category = "Settings",   SortOrder = 3,  IsAssignable = true },
            new() { Id = Guid.Parse("70000000-0000-0000-0000-000000000004"), Key = "users.edit",         Name = "Edit Users",              Description = "Edit user details and roles",          Category = "Settings",   SortOrder = 4,  IsAssignable = true },
            new() { Id = Guid.Parse("70000000-0000-0000-0000-000000000005"), Key = "users.delete",       Name = "Delete Users",            Description = "Delete/deactivate users",               Category = "Settings",   SortOrder = 5,  IsAssignable = true },
            // Roles Management
            new() { Id = Guid.Parse("80000000-0000-0000-0000-000000000001"), Key = "roles.view",         Name = "View Roles",              Description = "View roles list",                      Category = "Roles",     SortOrder = 1,  IsAssignable = true },
            new() { Id = Guid.Parse("80000000-0000-0000-0000-000000000002"), Key = "roles.create",       Name = "Create Roles",            Description = "Create new roles",                     Category = "Roles",     SortOrder = 2,  IsAssignable = true },
            new() { Id = Guid.Parse("80000000-0000-0000-0000-000000000003"), Key = "roles.edit",         Name = "Edit Roles",              Description = "Edit roles and their permissions",     Category = "Roles",     SortOrder = 3,  IsAssignable = true },
            new() { Id = Guid.Parse("80000000-0000-0000-0000-000000000004"), Key = "roles.delete",       Name = "Delete Roles",            Description = "Delete custom roles",                  Category = "Roles",     SortOrder = 4,  IsAssignable = true },
        };

        modelBuilder.Entity<Permission>().HasData(permissions);
    }

    private static void SeedRoles(ModelBuilder modelBuilder)
    {
        var adminRoleId  = Guid.Parse("a0000000-0000-0000-0000-000000000001");
        var ceoRoleId    = Guid.Parse("a0000000-0000-0000-0000-000000000002");
        var secretaryRoleId = Guid.Parse("a0000000-0000-0000-0000-000000000003");
        var hrRoleId     = Guid.Parse("a0000000-0000-0000-0000-000000000004");
        var agentRoleId  = Guid.Parse("a0000000-0000-0000-0000-000000000005");

        var roles = new List<Role>
        {
            new() { Id = adminRoleId,    Name = "Admin",     DisplayName = "Administrator", Description = "Full access to all features",  SortOrder = 1, IsSystem = true  },
            new() { Id = ceoRoleId,       Name = "CEO-GM",    DisplayName = "CEO / General Manager", Description = "Full view, limited management", SortOrder = 2, IsSystem = false },
            new() { Id = secretaryRoleId, Name = "Secretary", DisplayName = "Secretary",    Description = "View all, create/edit limited",    SortOrder = 3, IsSystem = false },
            new() { Id = hrRoleId,        Name = "HR",        DisplayName = "HR Manager",   Description = "Manage employees, view clients",  SortOrder = 4, IsSystem = false },
            new() { Id = agentRoleId,     Name = "Employee",  DisplayName = "Agent",        Description = "View own assigned clients only",   SortOrder = 5, IsSystem = true  },
        };

        modelBuilder.Entity<Role>().HasData(roles);

        // RolePermission assignments — Admin gets everything
        var rolePermissions = new List<RolePermission>();

        // Admin: all permissions
        foreach (var perm in PermissionsSeed.AllPermissionKeys)
            rolePermissions.Add(new RolePermission { RoleId = adminRoleId, PermissionId = PermissionsSeed.IdOf(perm) });

        // CEO/GM: dashboard, view all, limited management
        foreach (var perm in PermissionsSeed.CeoPermissions)
            rolePermissions.Add(new RolePermission { RoleId = ceoRoleId, PermissionId = PermissionsSeed.IdOf(perm) });

        // Secretary: view all, create limited
        foreach (var perm in PermissionsSeed.SecretaryPermissions)
            rolePermissions.Add(new RolePermission { RoleId = secretaryRoleId, PermissionId = PermissionsSeed.IdOf(perm) });

        // HR: view employees/clients/invoices, manage employees
        foreach (var perm in PermissionsSeed.HrPermissions)
            rolePermissions.Add(new RolePermission { RoleId = hrRoleId, PermissionId = PermissionsSeed.IdOf(perm) });

        // Agent: own data only
        foreach (var perm in PermissionsSeed.AgentPermissions)
            rolePermissions.Add(new RolePermission { RoleId = agentRoleId, PermissionId = PermissionsSeed.IdOf(perm) });

        modelBuilder.Entity<RolePermission>().HasData(rolePermissions);
    }
}

/// <summary>
/// Static seed data references so we can build the permission ID map once.
/// </summary>
file static class PermissionsSeed
{
    // Permission IDs
    public static readonly Guid
        DashboardView   = Guid.Parse("10000000-0000-0000-0000-000000000001"),

        CustView        = Guid.Parse("20000000-0000-0000-0000-000000000001"),
        CustCreate      = Guid.Parse("20000000-0000-0000-0000-000000000002"),
        CustEdit        = Guid.Parse("20000000-0000-0000-0000-000000000003"),
        CustDelete      = Guid.Parse("20000000-0000-0000-0000-000000000004"),

        InvView         = Guid.Parse("30000000-0000-0000-0000-000000000001"),
        InvCreate       = Guid.Parse("30000000-0000-0000-0000-000000000002"),
        InvEdit         = Guid.Parse("30000000-0000-0000-0000-000000000003"),
        InvDelete       = Guid.Parse("30000000-0000-0000-0000-000000000004"),
        InvSend         = Guid.Parse("30000000-0000-0000-0000-000000000005"),

        PayView         = Guid.Parse("40000000-0000-0000-0000-000000000001"),
        PayCreate       = Guid.Parse("40000000-0000-0000-0000-000000000002"),
        PayDelete       = Guid.Parse("40000000-0000-0000-0000-000000000003"),
        PayStripe       = Guid.Parse("40000000-0000-0000-0000-000000000004"),

        ReportsView     = Guid.Parse("50000000-0000-0000-0000-000000000001"),

        EmpView         = Guid.Parse("60000000-0000-0000-0000-000000000001"),
        EmpCreate       = Guid.Parse("60000000-0000-0000-0000-000000000002"),
        EmpEdit         = Guid.Parse("60000000-0000-0000-0000-000000000003"),
        EmpDelete       = Guid.Parse("60000000-0000-0000-0000-000000000004"),

        SettingsView    = Guid.Parse("70000000-0000-0000-0000-000000000001"),
        UsersView       = Guid.Parse("70000000-0000-0000-0000-000000000002"),
        UsersCreate     = Guid.Parse("70000000-0000-0000-0000-000000000003"),
        UsersEdit       = Guid.Parse("70000000-0000-0000-0000-000000000004"),
        UsersDelete     = Guid.Parse("70000000-0000-0000-0000-000000000005"),

        RolesView       = Guid.Parse("80000000-0000-0000-0000-000000000001"),
        RolesCreate     = Guid.Parse("80000000-0000-0000-0000-000000000002"),
        RolesEdit       = Guid.Parse("80000000-0000-0000-0000-000000000003"),
        RolesDelete     = Guid.Parse("80000000-0000-0000-0000-000000000004");

    static readonly Dictionary<string, Guid> _map = new()
    {
        ["dashboard.view"]    = DashboardView,
        ["customers.view"]    = CustView,
        ["customers.create"]  = CustCreate,
        ["customers.edit"]    = CustEdit,
        ["customers.delete"]  = CustDelete,
        ["invoices.view"]     = InvView,
        ["invoices.create"]   = InvCreate,
        ["invoices.edit"]     = InvEdit,
        ["invoices.delete"]   = InvDelete,
        ["invoices.send"]     = InvSend,
        ["payments.view"]     = PayView,
        ["payments.create"]   = PayCreate,
        ["payments.delete"]   = PayDelete,
        ["payments.stripe"]   = PayStripe,
        ["reports.view"]      = ReportsView,
        ["employees.view"]    = EmpView,
        ["employees.create"]  = EmpCreate,
        ["employees.edit"]    = EmpEdit,
        ["employees.delete"]  = EmpDelete,
        ["settings.view"]     = SettingsView,
        ["users.view"]        = UsersView,
        ["users.create"]      = UsersCreate,
        ["users.edit"]        = UsersEdit,
        ["users.delete"]      = UsersDelete,
        ["roles.view"]        = RolesView,
        ["roles.create"]      = RolesCreate,
        ["roles.edit"]        = RolesEdit,
        ["roles.delete"]      = RolesDelete,
    };

    public static Guid IdOf(string key) => _map[key];

    public static readonly string[] AllPermissionKeys = _map.Keys.ToArray();

    public static readonly string[] CeoPermissions = {
        "dashboard.view", "customers.view", "invoices.view", "payments.view", "reports.view",
        "employees.view", "customers.create", "invoices.create", "payments.create"
    };

    public static readonly string[] SecretaryPermissions = {
        "dashboard.view", "customers.view", "invoices.view", "payments.view",
        "customers.create", "invoices.create", "payments.create"
    };

    public static readonly string[] HrPermissions = {
        "dashboard.view", "customers.view", "invoices.view", "payments.view", "reports.view",
        "employees.view", "employees.create", "employees.edit", "customers.create"
    };

    public static readonly string[] AgentPermissions = {
        "dashboard.view", "customers.view", "invoices.view", "payments.view"
    };
}