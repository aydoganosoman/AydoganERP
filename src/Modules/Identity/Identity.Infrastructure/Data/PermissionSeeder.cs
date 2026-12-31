using System.Collections.Generic;
using System.Linq;
using Identity.Domain.Entities;

namespace Identity.Infrastructure.Data;

public static class PermissionSeeder
{
    private static readonly (string Code, string Description)[] Permissions =
    {
        ("product.create", "Allows creating inventory products"),
        ("product.read", "Allows reading inventory products"),
        ("product.update", "Allows modifying inventory products"),
        ("product.delete", "Allows deleting inventory products"),
        ("inventory.warehouses.read", "Allows reading warehouses and warehouse stock balances"),
        ("inventory.warehouses.manage", "Allows creating, updating and managing warehouses and stock thresholds"),
        ("inventory.movements.read", "Allows reading stock movements and stock documents"),
        ("inventory.movements.create", "Allows creating manual stock movements and stock vouchers"),
        ("inventory.transfers.manage", "Allows creating, dispatching, receiving and cancelling warehouse transfers"),
        ("inventory.counts.manage", "Allows creating, counting, posting and cancelling stock counts"),
        ("inventory.reservations.manage", "Allows creating, releasing and consuming stock reservations"),
        ("inventory.locations.manage", "Allows creating, updating and managing warehouse locations"),
        ("inventory.lots.manage", "Allows creating, managing and tracking stock lots and expiry dates"),
        ("inventory.reports.read", "Allows reading inventory stock and low-stock reports"),
        ("user.invite", "Allows inviting new users to the tenant"),
        ("user.read", "Allows reading the tenant's users and invitations"),
        ("user.manage", "Allows changing users' roles and status"),
        ("role.read", "Allows reading roles and permissions"),
        ("role.manage", "Allows managing the tenant's custom roles"),
        ("tenant.edit", "Allows modifying tenant details"),
        ("customer.create", "Allows creating customers"),
        ("customer.read", "Allows reading customers"),
        ("customer.update", "Allows modifying customers"),
        ("company.create", "Allows creating companies in the tenant"),
        ("company.read", "Allows reading the tenant's companies"),
        ("company.update", "Allows modifying the tenant's companies"),
        ("branch.create", "Allows creating branches inside a company"),
        ("branch.read", "Allows reading branches inside a company"),
        ("branch.update", "Allows modifying branches and their status or default flag"),
        ("einvoice.settings.manage", "Allows managing the company's e-invoice integrator account"),
        ("einvoice.read", "Allows reading e-document status and PDFs, and looking up e-invoice taxpayers"),
        ("einvoice.send", "Allows sending issued invoices as e-documents"),
        ("einvoice.answer", "Allows accepting or rejecting received commercial e-invoices"),
        ("finance.read", "Allows reading invoices"),
        ("finance.create", "Allows creating invoices"),
        ("finance.update", "Allows editing, issuing and cancelling invoices"),
        ("finance.accounts.read", "Allows reading financial accounts and balances"),
        ("finance.accounts.manage", "Allows creating, updating and toggling financial accounts"),
        ("finance.ledger.read", "Allows reading customer balances and statements"),
        ("finance.ledger.write", "Allows creating customer opening balance ledger entries"),
        ("finance.transactions.read", "Allows reading financial transactions and account statements"),
        ("finance.transactions.create", "Allows creating collections, payments, transfers and income/expense transactions"),
        ("finance.transactions.reverse", "Allows reversing posted financial transactions"),
        ("finance.allocations.manage", "Allows allocating and unallocating payments against invoices"),
        ("finance.reports.read", "Allows reading aging and cash flow financial reports"),
        ("finance.checks.read", "Allows reading checks and promissory notes portfolio"),
        ("finance.checks.manage", "Allows creating and transitioning checks and promissory notes"),
        ("finance.receipts.read", "Allows reading commercial and retail receipts"),
        ("finance.receipts.manage", "Allows creating, editing, posting and recording payments on receipts"),
        ("finance.receipts.cancel", "Allows cancelling commercial and retail receipts"),
        ("finance.receipts.convert", "Allows converting commercial and retail receipts into official invoices"),
        ("shared.categories.read", "Allows reading categories"),
        ("shared.categories.write", "Allows managing categories"),
        ("shared.folders.read", "Allows reading folders"),
        ("shared.folders.write", "Allows managing folders"),
        ("shared.groups.read", "Allows reading groups"),
        ("shared.groups.write", "Allows managing groups"),
        ("shared.tags.read", "Allows reading tags and tag groups"),
        ("shared.tags.write", "Allows managing tags and tag groups"),
        ("approvals.read", "Allows reading approval requests and decision history"),
        ("approvals.decide", "Allows approving, rejecting and cancelling approval requests"),
        ("approvals.policies.read", "Allows reading approval policies"),
        ("approvals.policies.manage", "Allows creating, updating and deleting approval policies"),
        ("quotes.read", "Allows reading quotes"),
        ("quotes.manage", "Allows creating, updating, submitting and cancelling quotes"),
        ("orders.read", "Allows reading orders"),
        ("orders.manage", "Allows creating, updating, submitting and cancelling orders"),
        ("orders.convert", "Allows converting approved orders into despatches or invoices"),
        ("reports.templates.read", "Allows reading report and print templates"),
        ("reports.templates.manage", "Allows creating, editing, cloning and managing report and print templates")
    };

    /// <summary>
    /// Adds missing permissions and grants only those to existing TenantAdmin roles,
    /// so a permission deliberately removed from a role stays removed.
    /// </summary>
    public static void Seed(IdentityDbContext db)
    {
        var existing = db.Permissions.Select(p => p.Code).ToHashSet();
        var added = Permissions
            .Where(p => !existing.Contains(p.Code))
            .Select(p => new Permission(p.Code, p.Description))
            .ToList();

        db.Permissions.AddRange(added);

        var tenantAdminRoles = db.Roles.Where(r => r.Name == "TenantAdmin").Select(r => r.Id).ToList();
        db.RolePermissions.AddRange(tenantAdminRoles.SelectMany(roleId =>
            added.Select(permission => new RolePermission(roleId, permission.Code))));

        db.SaveChanges();
    }
}
