using BuildingBlocks.Domain.Common;
using Identity.Domain.Entities;
using TenantManagement.Domain.Entities;
using TenantManagement.Domain.Enums;

namespace AydoganERP.Tests;

public sealed class BranchDomainTests
{
    [Fact]
    public void Create_NormalizesCodeAndIncrementsVersionOnUpdate()
    {
        var branch = Branch.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            "  ist-01 ",
            new BranchData("İstanbul Avrupa", BranchType.Branch, Phone: "0212 000 00 00"));

        Assert.Equal("IST-01", branch.Code);
        Assert.Equal("İstanbul Avrupa", branch.Name);
        Assert.Equal(BranchStatus.Active, branch.Status);
        Assert.Equal(1, branch.Version);

        branch.Update(new BranchData("İstanbul Avrupa Şube", BranchType.Store));

        Assert.Equal("İstanbul Avrupa Şube", branch.Name);
        Assert.Equal(BranchType.Store, branch.Type);
        Assert.Equal(2, branch.Version);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("IST 01")]
    [InlineData("ŞUBE-1")]
    [InlineData("ABCDEFGHIJKLMNOPQRSTUVWXYZ")]
    public void Create_RejectsInvalidCode(string invalidCode)
    {
        Assert.Throws<DomainException>(() =>
            Branch.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), invalidCode, new BranchData("Test")));
    }

    [Fact]
    public void DefaultBranch_CannotBeDeactivated()
    {
        var branch = Branch.CreateDefault(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        Assert.True(branch.IsDefault);
        Assert.Equal(Branch.DefaultCode, branch.Code);
        Assert.Throws<DomainException>(branch.Deactivate);
    }

    [Fact]
    public void PassiveBranch_CannotBeSetDefault()
    {
        var branch = Branch.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "ANK-01", new BranchData("Ankara"));
        branch.Deactivate();

        Assert.Equal(BranchStatus.Passive, branch.Status);
        Assert.Throws<DomainException>(() => branch.SetDefault(true));
    }

    [Fact]
    public void UserRole_RejectsBranchWithoutCompany()
    {
        Assert.Throws<ArgumentException>(() =>
            new UserRole(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), companyId: null, branchId: Guid.NewGuid()));
    }
}
