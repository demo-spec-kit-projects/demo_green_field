using Domain.Authorization;
using Domain.Memberships;
using Domain.Roles;
using Domain.Tenancy;
using Domain.Users;
using Infrastructure.Audit;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options, TenantScopeContext? tenantScope = null) : DbContext(options)
{
    private readonly TenantScopeContext scope = tenantScope ?? new TenantScopeContext();

    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<User> Users => Set<User>();
    public DbSet<TenantMembership> TenantMemberships => Set<TenantMembership>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<RoleAssignment> RoleAssignments => Set<RoleAssignment>();
    public DbSet<AuditOutboxRecord> AuditOutbox => Set<AuditOutboxRecord>();
    public DbSet<IdempotencyEntry> IdempotencyEntries => Set<IdempotencyEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AuditOutboxRecord>(entity =>
        {
            entity.HasKey(item => item.EventId);
            entity.Property(item => item.Payload).IsRequired();
            entity.HasIndex(item => item.PublishedAt);
        });
        modelBuilder.Entity<IdempotencyEntry>(entity =>
        {
            entity.HasKey(item => item.Id);
            entity.HasIndex(item => new { item.ActorId, item.OperationName, item.Key }).IsUnique();
            entity.Property(item => item.Status).IsRequired();
        });

        modelBuilder.Entity<Tenant>().HasQueryFilter(item => scope.IsPlatformScope || scope.TenantIds.Contains(item.Id));
        modelBuilder.Entity<User>().HasQueryFilter(item => scope.IsPlatformScope || TenantMemberships.Any(membership => membership.UserId == item.Id && scope.TenantIds.Contains(membership.TenantId)));
        modelBuilder.Entity<TenantMembership>().HasQueryFilter(item => scope.IsPlatformScope || scope.TenantIds.Contains(item.TenantId));
        modelBuilder.Entity<Role>().HasQueryFilter(item => scope.IsPlatformScope || item.TenantId == null || scope.TenantIds.Contains(item.TenantId.Value));
        modelBuilder.Entity<RoleAssignment>().HasQueryFilter(item => scope.IsPlatformScope || item.TenantId == null || scope.TenantIds.Contains(item.TenantId.Value));
        modelBuilder.Entity<Permission>().HasQueryFilter(item => scope.IsPlatformScope || item.ScopeType == "platform" || item.ScopeType == "resource" || scope.TenantIds.Contains(Guid.Parse(item.ScopeValue)));
        modelBuilder.Entity<RolePermission>().HasQueryFilter(item => scope.IsPlatformScope || item.Permission.ScopeType == "platform" || item.Permission.ScopeType == "resource" || scope.TenantIds.Contains(Guid.Parse(item.Permission.ScopeValue)));

        modelBuilder.Entity<Tenant>(entity =>
        {
            entity.HasKey(item => item.Id);
            entity.HasIndex(item => item.Name).IsUnique();
            entity.Property(item => item.Status).HasConversion<string>();
            entity.Property(item => item.Version).IsConcurrencyToken();
        });

        modelBuilder.Entity<Permission>(entity =>
        {
            entity.HasKey(item => item.Id);
            entity.Ignore(item => item.Key);
            entity.HasIndex(item => new { item.Resource, item.Action, item.ScopeType, item.ScopeValue }).IsUnique();
            entity.Property(item => item.ScopeType).HasConversion<string>();
            entity.ToTable(table => table.HasCheckConstraint("CK_Permissions_ScopeType", "\"ScopeType\" IN ('platform', 'tenant', 'resource')"));
        });

        modelBuilder.Entity<RolePermission>(entity =>
        {
            entity.HasKey(item => item.Id);
            entity.HasOne<Role>().WithMany().HasForeignKey(item => item.RoleId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(item => item.Permission).WithMany().HasForeignKey("PermissionId").OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(item => new { item.RoleId, item.PermissionId }).IsUnique();
        });

        modelBuilder.Entity<RoleAssignment>(entity =>
        {
            entity.HasKey(item => item.Id);
            entity.HasOne<Role>().WithMany().HasForeignKey(item => item.RoleId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(item => new { item.PrincipalId, item.RoleId, item.TenantId }).IsUnique();
            entity.Property(item => item.Version).IsConcurrencyToken();
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(item => item.Id);
            entity.HasIndex(item => item.ExternalSubject).IsUnique();
            entity.HasIndex(item => item.Email).IsUnique();
            entity.Property(item => item.Status).HasConversion<string>();
            entity.Property(item => item.Version).IsConcurrencyToken();
        });

        modelBuilder.Entity<TenantMembership>(entity =>
        {
            entity.HasKey(item => item.Id);
            entity.HasIndex(item => new { item.UserId, item.TenantId }).IsUnique();
            entity.HasOne<User>().WithMany().HasForeignKey(item => item.UserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Tenant>().WithMany().HasForeignKey(item => item.TenantId).OnDelete(DeleteBehavior.Restrict);
            entity.Property(item => item.Status).HasConversion<string>();
            entity.Property(item => item.Version).IsConcurrencyToken();
        });

        modelBuilder.Entity<Role>(entity =>
        {
            entity.HasKey(item => item.Id);
            entity.HasIndex(item => new { item.Name, item.RoleType, item.TenantId }).IsUnique();
            entity.HasOne<Tenant>().WithMany().HasForeignKey(item => item.TenantId).OnDelete(DeleteBehavior.Restrict);
            entity.Property(item => item.RoleType).HasConversion<string>();
            entity.Property(item => item.Status).HasConversion<string>();
            entity.Property(item => item.Version).IsConcurrencyToken();
            entity.ToTable(table => table.HasCheckConstraint("CK_Roles_TenantScope", "(\"RoleType\" = 'Tenant' AND \"TenantId\" IS NOT NULL) OR (\"RoleType\" <> 'Tenant' AND \"TenantId\" IS NULL)"));
        });
    }
}
