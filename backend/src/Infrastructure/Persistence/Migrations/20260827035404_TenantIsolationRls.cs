using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TenantIsolationRls : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER TABLE "Tenants" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "Tenants" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantScope_Tenants" ON "Tenants"
                    USING (
                        COALESCE(current_setting('app.platform_scope', true), 'false') = 'true'
                        OR "Id" = ANY(string_to_array(COALESCE(current_setting('app.tenant_ids', true), ''), ',')::uuid[])
                    );

                ALTER TABLE "TenantMemberships" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "TenantMemberships" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantScope_TenantMemberships" ON "TenantMemberships"
                    USING (
                        COALESCE(current_setting('app.platform_scope', true), 'false') = 'true'
                        OR "TenantId" = ANY(string_to_array(COALESCE(current_setting('app.tenant_ids', true), ''), ',')::uuid[])
                    );

                ALTER TABLE "Roles" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "Roles" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantScope_Roles" ON "Roles"
                    USING (
                        COALESCE(current_setting('app.platform_scope', true), 'false') = 'true'
                        OR "TenantId" IS NULL
                        OR "TenantId" = ANY(string_to_array(COALESCE(current_setting('app.tenant_ids', true), ''), ',')::uuid[])
                    );

                ALTER TABLE "RoleAssignments" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "RoleAssignments" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantScope_RoleAssignments" ON "RoleAssignments"
                    USING (
                        COALESCE(current_setting('app.platform_scope', true), 'false') = 'true'
                        OR "TenantId" IS NULL
                        OR "TenantId" = ANY(string_to_array(COALESCE(current_setting('app.tenant_ids', true), ''), ',')::uuid[])
                    );

                ALTER TABLE "Users" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "Users" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantScope_Users" ON "Users"
                    USING (
                        COALESCE(current_setting('app.platform_scope', true), 'false') = 'true'
                        OR EXISTS (
                            SELECT 1
                            FROM "TenantMemberships" membership
                            WHERE membership."UserId" = "Users"."Id"
                              AND membership."TenantId" = ANY(string_to_array(COALESCE(current_setting('app.tenant_ids', true), ''), ',')::uuid[])
                        )
                    );
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP POLICY IF EXISTS "TenantScope_Users" ON "Users";
                ALTER TABLE "Users" DISABLE ROW LEVEL SECURITY;
                DROP POLICY IF EXISTS "TenantScope_RoleAssignments" ON "RoleAssignments";
                ALTER TABLE "RoleAssignments" DISABLE ROW LEVEL SECURITY;
                DROP POLICY IF EXISTS "TenantScope_Roles" ON "Roles";
                ALTER TABLE "Roles" DISABLE ROW LEVEL SECURITY;
                DROP POLICY IF EXISTS "TenantScope_TenantMemberships" ON "TenantMemberships";
                ALTER TABLE "TenantMemberships" DISABLE ROW LEVEL SECURITY;
                DROP POLICY IF EXISTS "TenantScope_Tenants" ON "Tenants";
                ALTER TABLE "Tenants" DISABLE ROW LEVEL SECURITY;
                """);
        }
    }
}
