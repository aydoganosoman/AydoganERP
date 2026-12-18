using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace AydoganERP.Tests.Integration;

[Collection(PostgresCollection.Name)]
public class UserAccessTests
{
    private const string Password = "Test-Pass-1";

    private readonly PostgresFixture _fixture;
    private readonly HttpClient _client;

    public UserAccessTests(PostgresFixture fixture)
    {
        _fixture = fixture;
        _client = fixture.Factory.CreateClient();
    }

    // --- Per-company access ---

    [Fact]
    public async Task User_HasDifferentPermissionsPerCompany()
    {
        var admin = await RegisterAsync();
        var second = await CreateCompanyAsync(admin, "Ikinci");
        var accountant = await CreateRoleAsync(admin, "Muhasebe", "customer.read", "customer.create");
        var viewer = await CreateRoleAsync(admin, "Goruntuleyici", "customer.read");

        var member = await InviteAndAcceptAsync(admin, (accountant, admin.DefaultCompany), (viewer, second));

        var inDefault = await TokenAsync(member, admin.TenantId, admin.DefaultCompany);
        var inSecond = await TokenAsync(member, admin.TenantId, second);

        Assert.Equal(HttpStatusCode.Created, (await SendAsync(HttpMethod.Post, "/api/customers/", inDefault, Customer("A-1"))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(HttpMethod.Post, "/api/customers/", inSecond, Customer("B-1"))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(HttpMethod.Get, "/api/customers/", inSecond)).StatusCode);
    }

    [Fact]
    public async Task CompanyScopedUser_CannotEnterOtherCompanies_OrSeeTheirData()
    {
        var admin = await RegisterAsync();
        var second = await CreateCompanyAsync(admin, "Ikinci");
        Assert.Equal(HttpStatusCode.Created, (await SendAsync(HttpMethod.Post, "/api/customers/", admin.Token, Customer("GIZLI"))).StatusCode);
        var role = await CreateRoleAsync(admin, "Okuyucu", "customer.read");
        var member = await InviteAndAcceptAsync(admin, (role, second));

        var forbidden = await SendAsync(HttpMethod.Post, "/api/identity/token", member.UserToken,
            new { tenantId = admin.TenantId, companyId = admin.DefaultCompany });
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);

        // Without a company choice the user lands on the only company they can reach.
        var response = await SendAsync(HttpMethod.Post, "/api/identity/token", member.UserToken, new { tenantId = admin.TenantId });
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(second, body.GetProperty("companyId").GetString());
        Assert.Equal(1, body.GetProperty("companies").GetArrayLength());

        var list = await (await SendAsync(HttpMethod.Get, "/api/customers/", body.GetProperty("accessToken").GetString())).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(0, list.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task TenantWideRole_ReachesEveryCompany()
    {
        var admin = await RegisterAsync();
        var second = await CreateCompanyAsync(admin, "Ikinci");
        var role = await CreateRoleAsync(admin, "Okuyucu", "customer.read");
        var member = await InviteAndAcceptAsync(admin, (role, null));

        Assert.Equal(HttpStatusCode.OK, (await SendAsync(HttpMethod.Get, "/api/customers/", await TokenAsync(member, admin.TenantId, second))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(HttpMethod.Get, "/api/customers/", await TokenAsync(member, admin.TenantId, admin.DefaultCompany))).StatusCode);
    }

    [Fact]
    public async Task MemberWithoutRoles_CannotGetToken()
    {
        var admin = await RegisterAsync();
        var role = await CreateRoleAsync(admin, "Okuyucu", "customer.read");
        var member = await InviteAndAcceptAsync(admin, (role, null));

        Assert.Equal(HttpStatusCode.NoContent, (await SetAssignmentsAsync(admin, member.UserId)).StatusCode);

        var response = await SendAsync(HttpMethod.Post, "/api/identity/token", member.UserToken, new { tenantId = admin.TenantId });
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task DuplicateAssignments_AreStoredOnce()
    {
        var admin = await RegisterAsync();
        var role = await CreateRoleAsync(admin, "Okuyucu", "customer.read");
        var member = await InviteAndAcceptAsync(admin, (role, null));

        Assert.Equal(HttpStatusCode.NoContent, (await SetAssignmentsAsync(admin, member.UserId, (role, null), (role, null))).StatusCode);

        Assert.Equal(1L, await MasterScalarAsync<long>($"""SELECT count(*) FROM master.user_roles WHERE "UserId" = '{member.UserId}'"""));
    }

    [Fact]
    public async Task Database_RejectsDuplicateTenantWideAssignment()
    {
        var admin = await RegisterAsync();
        var role = await CreateRoleAsync(admin, "Okuyucu", "customer.read");
        var member = await InviteAndAcceptAsync(admin, (role, null));

        await Assert.ThrowsAnyAsync<Npgsql.PostgresException>(() => PostgresFixture.ExecuteAsync(_fixture.MasterAdminConnection, $"""
            INSERT INTO master.user_roles ("Id", "UserId", "RoleId", "TenantId", "CompanyId")
            VALUES (gen_random_uuid(), '{member.UserId}', '{role}', '{admin.TenantId}', NULL)
            """));
    }

    // --- Invitations ---

    [Fact]
    public async Task InvitationToken_IsStoredOnlyAsHash()
    {
        var admin = await RegisterAsync();
        var role = await CreateRoleAsync(admin, "Okuyucu", "customer.read");

        var invitation = await InviteAsync(admin, Email(), (role, null));

        Assert.Equal(0L, await MasterScalarAsync<long>($"""SELECT count(*) FROM master.invitations WHERE "TokenHash" = '{invitation.Token}'"""));
    }

    [Fact]
    public async Task UserLimit_FollowsThePlan_UntilItIsSetByHand()
    {
        var admin = await RegisterAsync();   // Basic plan: 5 users, the admin is the first
        var role = await CreateRoleAsync(admin, "Okuyucu", "customer.read");
        for (var i = 0; i < 4; i++)
        {
            await InviteAsync(admin, Email(), (role, null));
        }

        var refused = await SendAsync(HttpMethod.Post, "/api/invitations/", admin.Token, InviteBody(Email(), (role, null)));
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Contains("kullanıcı sınırına", await refused.Content.ReadAsStringAsync());

        // A hand-set limit replaces the plan's.
        await PostgresFixture.ExecuteAsync(_fixture.MasterAdminConnection,
            $"""UPDATE master.tenants SET "UserLimitOverride" = 6 WHERE "Id" = '{admin.TenantId}'""");
        await InviteAsync(admin, Email(), (role, null));
        Assert.Equal(HttpStatusCode.BadRequest,
            (await SendAsync(HttpMethod.Post, "/api/invitations/", admin.Token, InviteBody(Email(), (role, null)))).StatusCode);

        // 0 means no limit.
        await PostgresFixture.ExecuteAsync(_fixture.MasterAdminConnection,
            $"""UPDATE master.tenants SET "UserLimitOverride" = 0 WHERE "Id" = '{admin.TenantId}'""");
        await InviteAsync(admin, Email(), (role, null));
    }

    [Fact]
    public async Task Invitation_CanBeUsedOnlyOnce()
    {
        var admin = await RegisterAsync();
        var role = await CreateRoleAsync(admin, "Okuyucu", "customer.read");
        var invitation = await InviteAsync(admin, Email(), (role, null));

        Assert.Equal(HttpStatusCode.OK, (await AcceptAsync(invitation.Token, Password)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await AcceptAsync(invitation.Token, Password)).StatusCode);
    }

    [Fact]
    public async Task ConcurrentAccept_JoinsExactlyOnce()
    {
        var admin = await RegisterAsync();
        var role = await CreateRoleAsync(admin, "Okuyucu", "customer.read");
        var invitation = await InviteAsync(admin, Email(), (role, null));

        var results = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => AcceptAsync(invitation.Token, Password)));

        Assert.Equal(1, results.Count(r => r.StatusCode == HttpStatusCode.OK));
    }

    [Fact]
    public async Task RevokedAndExpiredInvitations_AreRejected()
    {
        var admin = await RegisterAsync();
        var role = await CreateRoleAsync(admin, "Okuyucu", "customer.read");
        var revoked = await InviteAsync(admin, Email(), (role, null));
        var expired = await InviteAsync(admin, Email(), (role, null));

        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(HttpMethod.Delete, $"/api/invitations/{revoked.Id}", admin.Token)).StatusCode);
        await PostgresFixture.ExecuteAsync(_fixture.MasterAdminConnection,
            $"""UPDATE master.invitations SET "ExpiresAt" = now() - interval '1 minute' WHERE "Id" = '{expired.Id}'""");

        Assert.Equal(HttpStatusCode.BadRequest, (await AcceptAsync(revoked.Token, Password)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await AcceptAsync(expired.Token, Password)).StatusCode);
    }

    [Fact]
    public async Task NewInvitation_ReplacesEarlierOne()
    {
        var admin = await RegisterAsync();
        var role = await CreateRoleAsync(admin, "Okuyucu", "customer.read");
        var email = Email();
        var first = await InviteAsync(admin, email, (role, null));
        var second = await InviteAsync(admin, email, (role, null));

        Assert.Equal(HttpStatusCode.BadRequest, (await AcceptAsync(first.Token, Password)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await AcceptAsync(second.Token, Password)).StatusCode);
    }

    [Fact]
    public async Task ExistingUser_MustProveTheirPassword_ToAccept()
    {
        var otherTenant = await RegisterAsync();
        var admin = await RegisterAsync();
        var role = await CreateRoleAsync(admin, "Okuyucu", "customer.read");
        var invitation = await InviteAsync(admin, otherTenant.Email, (role, null));

        Assert.Equal(HttpStatusCode.BadRequest, (await AcceptAsync(invitation.Token, "Baska-Parola-9")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await AcceptAsync(invitation.Token, Password)).StatusCode);

        var login = await LoginAsync(otherTenant.Email, Password);
        Assert.Equal(2, login.GetProperty("tenantMemberships").GetArrayLength());
    }

    [Fact]
    public async Task ExistingMember_CannotBeInvited()
    {
        var admin = await RegisterAsync();
        var role = await CreateRoleAsync(admin, "Okuyucu", "customer.read");

        var response = await SendAsync(HttpMethod.Post, "/api/invitations/", admin.Token, InviteBody(admin.Email, (role, null)));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("kisa")]
    public async Task ShortPasswords_AreRejected(string password)
    {
        var admin = await RegisterAsync();
        var role = await CreateRoleAsync(admin, "Okuyucu", "customer.read");
        var invitation = await InviteAsync(admin, Email(), (role, null));

        Assert.Equal(HttpStatusCode.BadRequest, (await AcceptAsync(invitation.Token, password)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.PostAsJsonAsync("/api/identity/register", new { email = Email(), password })).StatusCode);
    }

    // --- Privilege escalation ---

    [Fact]
    public async Task CannotInviteWithRoleBeyondOwnPermissions()
    {
        var admin = await RegisterAsync();
        var inviter = await MemberTokenAsync(admin, null, "user.invite", "customer.read");
        var adminRole = await TenantAdminRoleAsync(admin);

        var response = await SendAsync(HttpMethod.Post, "/api/invitations/", inviter, InviteBody(Email(), (adminRole, null)));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task CannotPromoteAnyoneBeyondOwnPermissions()
    {
        var admin = await RegisterAsync();
        var role = await CreateRoleAsync(admin, "Yonetici Yardimcisi", "user.manage");
        var manager = await InviteAndAcceptAsync(admin, (role, null));
        var managerToken = await TokenAsync(manager, admin.TenantId, admin.DefaultCompany);
        var adminRole = await TenantAdminRoleAsync(admin);

        var response = await SendAsync(HttpMethod.Put, $"/api/users/{manager.UserId}/assignments", managerToken,
            AssignmentsBody((adminRole, null)));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task CannotCreateRoleBeyondOwnPermissions()
    {
        var admin = await RegisterAsync();
        var token = await MemberTokenAsync(admin, null, "role.manage");

        var response = await SendAsync(HttpMethod.Post, "/api/roles/", token, new { name = "Kaçak", permissions = new[] { "customer.read" } });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task CannotDemoteOrSuspendSomeoneWithMorePermissions()
    {
        var admin = await RegisterAsync();
        var token = await MemberTokenAsync(admin, null, "user.manage");

        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(new HttpMethod("PATCH"), $"/api/users/{admin.UserId}/status", token, new { status = "Suspended" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(HttpMethod.Put, $"/api/users/{admin.UserId}/assignments", token, AssignmentsBody())).StatusCode);
    }

    [Fact]
    public async Task CompanyScopedRole_CannotManageAccess()
    {
        var admin = await RegisterAsync();
        var token = await MemberTokenAsync(admin, admin.DefaultCompany, "user.invite", "user.manage", "role.manage", "customer.read");
        var readerRole = await CreateRoleAsync(admin, "Okuyucu", "customer.read");

        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(HttpMethod.Post, "/api/invitations/", token, InviteBody(Email(), (readerRole, admin.DefaultCompany)))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(HttpMethod.Post, "/api/roles/", token, new { name = "Yeni", permissions = new[] { "customer.read" } })).StatusCode);
    }

    [Fact]
    public async Task AnotherTenantsRolesAndCompanies_CannotBeAssigned()
    {
        var admin = await RegisterAsync();
        var other = await RegisterAsync();
        var foreignRole = await CreateRoleAsync(other, "Yabanci", "customer.read");
        var ownRole = await CreateRoleAsync(admin, "Okuyucu", "customer.read");

        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(HttpMethod.Post, "/api/invitations/", admin.Token, InviteBody(Email(), (foreignRole, null)))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(HttpMethod.Post, "/api/invitations/", admin.Token, InviteBody(Email(), (ownRole, other.DefaultCompany)))).StatusCode);
    }

    [Fact]
    public async Task AnotherTenantsUsersRolesAndInvitations_AreUnreachable()
    {
        var owner = await RegisterAsync();
        var other = await RegisterAsync();
        var role = await CreateRoleAsync(owner, "Okuyucu", "customer.read");
        var invitation = await InviteAsync(owner, Email(), (role, null));

        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(new HttpMethod("PATCH"), $"/api/users/{owner.UserId}/status", other.Token, new { status = "Suspended" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(HttpMethod.Put, $"/api/users/{owner.UserId}/assignments", other.Token, AssignmentsBody())).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(HttpMethod.Put, $"/api/roles/{role}", other.Token, new { name = "Ele Gecirildi", permissions = new[] { "customer.read" } })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(HttpMethod.Delete, $"/api/roles/{role}", other.Token)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(HttpMethod.Delete, $"/api/invitations/{invitation.Id}", other.Token)).StatusCode);

        var users = await (await SendAsync(HttpMethod.Get, "/api/users/", other.Token)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, users.GetArrayLength());
        var invitations = await (await SendAsync(HttpMethod.Get, "/api/invitations/", other.Token)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(0, invitations.GetArrayLength());
    }

    [Fact]
    public async Task CompanyRole_DoesNotAuthorizeTenantActions_EvenNextToTenantWideRole()
    {
        var admin = await RegisterAsync();
        var viewer = await CreateRoleAsync(admin, "Okuyucu", "customer.read");
        var companyManager = await CreateRoleAsync(admin, "Sirket Yoneticisi", "user.invite", "user.manage", "user.read", "role.manage", "customer.read");
        var member = await InviteAndAcceptAsync(admin, (viewer, null), (companyManager, admin.DefaultCompany));
        var token = await TokenAsync(member, admin.TenantId, admin.DefaultCompany);

        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(HttpMethod.Post, "/api/invitations/", token, InviteBody(Email(), (viewer, null)))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(HttpMethod.Post, "/api/roles/", token, new { name = "Yeni", permissions = new[] { "customer.read" } })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(HttpMethod.Get, "/api/users/", token)).StatusCode);
    }

    [Fact]
    public async Task CompanyScopedAdmin_ManagesOnlyTheirOwnCompany()
    {
        var admin = await RegisterAsync();
        var second = await CreateCompanyAsync(admin, "Ikinci");
        var role = await CreateRoleAsync(admin, "Sirket Yoneticisi", "company.read", "company.update", "company.create");
        var member = await InviteAndAcceptAsync(admin, (role, admin.DefaultCompany));
        var token = await TokenAsync(member, admin.TenantId, admin.DefaultCompany);

        Assert.Equal(HttpStatusCode.OK, (await SendAsync(HttpMethod.Put, $"/api/companies/{admin.DefaultCompany}", token, new { name = "Kendi Sirketim" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(HttpMethod.Put, $"/api/companies/{second}", token, new { name = "Ele Gecirildi" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(HttpMethod.Get, $"/api/companies/{second}", token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(new HttpMethod("PATCH"), $"/api/companies/{second}/status", token, new { status = 1 })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(HttpMethod.Post, "/api/companies/", token, new { name = "Yeni Sirket" })).StatusCode);

        var list = await (await SendAsync(HttpMethod.Get, "/api/companies/", token)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(admin.DefaultCompany, Assert.Single(list.EnumerateArray()).GetProperty("id").GetString());
    }

    // --- Last administrator ---

    [Fact]
    public async Task LastAdmin_CannotBeSuspendedOrDemoted()
    {
        var admin = await RegisterAsync();

        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(new HttpMethod("PATCH"), $"/api/users/{admin.UserId}/status", admin.Token, new { status = "Suspended" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await SetAssignmentsAsync(admin, admin.UserId)).StatusCode);

        Assert.Equal(1L, await MasterScalarAsync<long>($"""SELECT count(*) FROM master.user_roles WHERE "UserId" = '{admin.UserId}'"""));
        Assert.Equal("Active", await MasterScalarAsync<string>($"""SELECT "Status" FROM master.tenant_users WHERE "UserId" = '{admin.UserId}'"""));
    }

    [Fact]
    public async Task CompanyScopedTenantAdmin_DoesNotCountAsLastAdmin()
    {
        var admin = await RegisterAsync();
        var adminRole = await TenantAdminRoleAsync(admin);
        await InviteAndAcceptAsync(admin, (adminRole, admin.DefaultCompany));

        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(new HttpMethod("PATCH"), $"/api/users/{admin.UserId}/status", admin.Token, new { status = "Suspended" })).StatusCode);
    }

    [Fact]
    public async Task AdminCanLeave_WhenAnotherAdminRemains()
    {
        var admin = await RegisterAsync();
        var adminRole = await TenantAdminRoleAsync(admin);
        await InviteAndAcceptAsync(admin, (adminRole, null));

        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(new HttpMethod("PATCH"), $"/api/users/{admin.UserId}/status", admin.Token, new { status = "Suspended" })).StatusCode);
    }

    [Fact]
    public async Task TwoAdminsSuspendingEachOther_LeavesOneActive()
    {
        var admin = await RegisterAsync();
        var adminRole = await TenantAdminRoleAsync(admin);
        var second = await InviteAndAcceptAsync(admin, (adminRole, null));
        var secondToken = await TokenAsync(second, admin.TenantId, admin.DefaultCompany);

        await Task.WhenAll(
            SendAsync(new HttpMethod("PATCH"), $"/api/users/{second.UserId}/status", admin.Token, new { status = "Suspended" }),
            SendAsync(new HttpMethod("PATCH"), $"/api/users/{admin.UserId}/status", secondToken, new { status = "Suspended" }));

        Assert.Equal(1L, await MasterScalarAsync<long>(
            $"""SELECT count(*) FROM master.tenant_users WHERE "TenantId" = '{admin.TenantId}' AND "Status" = 'Active'"""));
    }

    // --- Membership status and roles ---

    [Fact]
    public async Task SuspendedMember_CannotGetToken_UntilReactivated()
    {
        var admin = await RegisterAsync();
        var role = await CreateRoleAsync(admin, "Okuyucu", "customer.read");
        var member = await InviteAndAcceptAsync(admin, (role, null));

        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(new HttpMethod("PATCH"), $"/api/users/{member.UserId}/status", admin.Token, new { status = "Suspended" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(HttpMethod.Post, "/api/identity/token", member.UserToken, new { tenantId = admin.TenantId })).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(new HttpMethod("PATCH"), $"/api/users/{member.UserId}/status", admin.Token, new { status = "Active" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(HttpMethod.Post, "/api/identity/token", member.UserToken, new { tenantId = admin.TenantId })).StatusCode);
    }

    [Fact]
    public async Task InvalidStatus_IsRejected()
    {
        var admin = await RegisterAsync();

        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(new HttpMethod("PATCH"), $"/api/users/{admin.UserId}/status", admin.Token, new { status = "Owner" })).StatusCode);
    }

    [Fact]
    public async Task TenantAdminRole_IsProtected()
    {
        var admin = await RegisterAsync();
        var adminRole = await TenantAdminRoleAsync(admin);

        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(HttpMethod.Put, $"/api/roles/{adminRole}", admin.Token, new { name = "Baska", permissions = new[] { "customer.read" } })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(HttpMethod.Delete, $"/api/roles/{adminRole}", admin.Token)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(HttpMethod.Post, "/api/roles/", admin.Token, new { name = "tenantadmin", permissions = new[] { "customer.read" } })).StatusCode);
    }

    [Fact]
    public async Task CustomRole_CanBeUpdatedAndDeleted_ButNotWhileAssigned()
    {
        var admin = await RegisterAsync();
        var role = await CreateRoleAsync(admin, "Okuyucu", "customer.read");

        Assert.Equal(HttpStatusCode.OK, (await SendAsync(HttpMethod.Put, $"/api/roles/{role}", admin.Token, new { name = "Yeni Ad", permissions = new[] { "customer.read", "product.read" } })).StatusCode);
        Assert.Equal(2L, await MasterScalarAsync<long>($"""SELECT count(*) FROM master.role_permissions WHERE "RoleId" = '{role}'"""));

        var member = await InviteAndAcceptAsync(admin, (role, null));
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(HttpMethod.Delete, $"/api/roles/{role}", admin.Token)).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await SetAssignmentsAsync(admin, member.UserId)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(HttpMethod.Delete, $"/api/roles/{role}", admin.Token)).StatusCode);
    }

    [Fact]
    public async Task UnknownPermission_IsRejected()
    {
        var admin = await RegisterAsync();

        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(HttpMethod.Post, "/api/roles/", admin.Token, new { name = "Hatali", permissions = new[] { "yok.boyle" } })).StatusCode);
    }

    [Fact]
    public async Task AccessEndpoints_RequirePermissions()
    {
        var admin = await RegisterAsync();
        var token = await MemberTokenAsync(admin, null, "customer.read");

        foreach (var path in new[] { "/api/users/", "/api/roles/", "/api/permissions", "/api/invitations/" })
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(HttpMethod.Get, path, null)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(HttpMethod.Get, path, token)).StatusCode);
        }
    }

    // --- Helpers ---

    private static string Email() => "u" + Guid.NewGuid().ToString("N") + "@test.local";

    private static object Customer(string code) => new { code, customerName = "Musteri", type = 0, partyType = 2 };

    private static object AssignmentsBody(params (string RoleId, string? CompanyId)[] assignments) =>
        new { assignments = assignments.Select(a => new { roleId = a.RoleId, companyId = a.CompanyId }) };

    private static object InviteBody(string email, params (string RoleId, string? CompanyId)[] assignments) =>
        new { email, assignments = assignments.Select(a => new { roleId = a.RoleId, companyId = a.CompanyId }) };

    private Task<T> MasterScalarAsync<T>(string sql) => PostgresFixture.ScalarAsync<T>(_fixture.MasterAdminConnection, sql);

    private Task<HttpResponseMessage> SetAssignmentsAsync(Admin admin, string userId, params (string RoleId, string? CompanyId)[] assignments) =>
        SendAsync(HttpMethod.Put, $"/api/users/{userId}/assignments", admin.Token, AssignmentsBody(assignments));

    private Task<HttpResponseMessage> AcceptAsync(string token, string password) =>
        _client.PostAsJsonAsync("/api/invitations/accept", new { token, password });

    private async Task<string> TenantAdminRoleAsync(Admin admin)
    {
        var roles = await (await SendAsync(HttpMethod.Get, "/api/roles/", admin.Token)).Content.ReadFromJsonAsync<JsonElement>();
        return roles.EnumerateArray().Single(r => r.GetProperty("name").GetString() == "TenantAdmin").GetProperty("id").GetString()!;
    }

    private async Task<string> CreateRoleAsync(Admin admin, string name, params string[] permissions)
    {
        var response = await SendAsync(HttpMethod.Post, "/api/roles/", admin.Token, new { name, permissions });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;
    }

    private async Task<string> CreateCompanyAsync(Admin admin, string name)
    {
        var response = await SendAsync(HttpMethod.Post, "/api/companies/", admin.Token, new { name });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;
    }

    private async Task<(string Id, string Token)> InviteAsync(Admin admin, string email, params (string RoleId, string? CompanyId)[] assignments)
    {
        var response = await SendAsync(HttpMethod.Post, "/api/invitations/", admin.Token, InviteBody(email, assignments));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return (body.GetProperty("id").GetString()!, body.GetProperty("token").GetString()!);
    }

    private async Task<Member> InviteAndAcceptAsync(Admin admin, params (string RoleId, string? CompanyId)[] assignments)
    {
        var email = Email();
        var invitation = await InviteAsync(admin, email, assignments);

        var accepted = await AcceptAsync(invitation.Token, Password);
        Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);

        var userId = (await accepted.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("userId").GetString()!;
        var login = await LoginAsync(email, Password);
        return new Member(userId, login.GetProperty("userToken").GetString()!);
    }

    /// <summary>Creates a member with a new role and returns their tenant token.</summary>
    private async Task<string> MemberTokenAsync(Admin admin, string? companyId, params string[] permissions)
    {
        var role = await CreateRoleAsync(admin, "Rol " + Guid.NewGuid().ToString("N"), permissions);
        var member = await InviteAndAcceptAsync(admin, (role, companyId));
        return await TokenAsync(member, admin.TenantId, admin.DefaultCompany);
    }

    private async Task<string> TokenAsync(Member member, string tenantId, string companyId)
    {
        var response = await SendAsync(HttpMethod.Post, "/api/identity/token", member.UserToken, new { tenantId, companyId });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString()!;
    }

    private async Task<JsonElement> LoginAsync(string email, string password)
    {
        var response = await _client.PostAsJsonAsync("/api/identity/login", new { email, password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private async Task<Admin> RegisterAsync()
    {
        var email = Email();
        var register = await _client.PostAsJsonAsync("/api/identity/register",
            new { email, password = Password, tenantName = "Firma", subdomain = "s" + Guid.NewGuid().ToString("N") });
        Assert.Equal(HttpStatusCode.OK, register.StatusCode);
        var userId = (await register.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("userId").GetString()!;

        var login = default(JsonElement);
        await PostgresFixture.WaitUntilAsync(async () =>
        {
            login = await LoginAsync(email, Password);
            return login.GetProperty("tenantMemberships").GetArrayLength() > 0;
        }, "tenant membership");

        var userToken = login.GetProperty("userToken").GetString()!;
        var tenantId = login.GetProperty("tenantMemberships")[0].GetProperty("tenantId").GetString()!;
        var response = await SendAsync(HttpMethod.Post, "/api/identity/token", userToken, new { tenantId });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        return new Admin(userId, email, tenantId, body.GetProperty("companyId").GetString()!, body.GetProperty("accessToken").GetString()!);
    }

    private Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, string? token = null, object? body = null)
    {
        var request = new HttpRequestMessage(method, path);
        if (token != null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }
        if (body != null)
        {
            request.Content = JsonContent.Create(body);
        }

        return _client.SendAsync(request);
    }

    private sealed record Admin(string UserId, string Email, string TenantId, string DefaultCompany, string Token);
    private sealed record Member(string UserId, string UserToken);
}
