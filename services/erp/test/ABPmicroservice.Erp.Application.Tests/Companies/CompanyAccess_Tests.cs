using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Security.Claims;
using Xunit;

namespace ABPmicroservice.Erp.Companies;

public class CompanyAccess_Tests : ErpApplicationTestBase
{
    private readonly ICompanyAccessAppService _access;
    private readonly ICompanyAppService _companies;
    private readonly CompanyResolver _resolver;

    public CompanyAccess_Tests()
    {
        _access = GetRequiredService<ICompanyAccessAppService>();
        _companies = GetRequiredService<ICompanyAppService>();
        _resolver = GetRequiredService<CompanyResolver>();
    }

    [Fact]
    public async Task The_Seeded_Administrator_Has_Every_Company()
    {
        var all = (await WithUnitOfWorkAsync(() => _access.GetCompaniesAsync())).Items;
        var mine = (await WithUnitOfWorkAsync(() => _companies.GetListAsync())).Items;

        mine.Select(c => c.Id).OrderBy(id => id).ShouldBe(all.Select(c => c.Id).OrderBy(id => id));

        var rows = (await WithUnitOfWorkAsync(() => _access.GetListAsync(new GetCompanyAccessListInput()))).Items;
        foreach (var company in all)
        {
            rows.ShouldContain(r => r.CompanyId == company.Id && r.PrincipalType == CompanyAccessPrincipalType.User && r.PrincipalName == "ADMIN");
            rows.ShouldContain(r => r.CompanyId == company.Id && r.PrincipalType == CompanyAccessPrincipalType.Role && r.PrincipalName == "ADMIN");
        }

        // The administrator role alone is enough, whatever the user is called.
        using (SignInAs("someone.else", "admin"))
        {
            (await WithUnitOfWorkAsync(() => _companies.GetListAsync())).Items.Count.ShouldBe(all.Count);
        }
    }

    [Fact]
    public async Task A_User_Without_Access_Sees_No_Company_And_Cannot_Open_One()
    {
        var us = await CompanyIdAsync(SecondCompanyName);

        using (SignInAs("clerk"))
        {
            (await WithUnitOfWorkAsync(() => _companies.GetListAsync())).Items.ShouldBeEmpty();
            (await WithUnitOfWorkAsync(() => _resolver.ResolveAsync(null))).ShouldBeNull();

            var ex = await Should.ThrowAsync<BusinessException>(() => WithUnitOfWorkAsync(() => _resolver.ResolveAsync(us)));
            ex.Code.ShouldBe(ErpErrorCodes.Companies.CompanyNotFound);
        }
    }

    [Fact]
    public async Task A_Role_Grant_Opens_Only_That_Company_And_Becomes_The_Fallback()
    {
        var us = await CompanyIdAsync(SecondCompanyName);
        var cronus = await CompanyIdAsync(DefaultCompanyName);

        await WithUnitOfWorkAsync(() => _access.CreateAsync(new CreateCompanyAccessDto
        {
            CompanyId = us,
            PrincipalType = CompanyAccessPrincipalType.Role,
            PrincipalName = " Accounts ",
        }));

        using (SignInAs("clerk", "accounts"))
        {
            (await WithUnitOfWorkAsync(() => _companies.GetListAsync())).Items.Select(c => c.Id).ShouldBe([us]);

            // The default company is not theirs, so they land on the one they have.
            (await WithUnitOfWorkAsync(() => _resolver.ResolveAsync(null))).Id.ShouldBe(us);
            (await WithUnitOfWorkAsync(() => _resolver.ResolveAsync(us))).Id.ShouldBe(us);
            await Should.ThrowAsync<BusinessException>(() => WithUnitOfWorkAsync(() => _resolver.ResolveAsync(cronus)));
        }
    }

    [Fact]
    public async Task Granting_Without_A_Company_Grants_Every_Company_Once()
    {
        var input = new CreateCompanyAccessDto { PrincipalType = CompanyAccessPrincipalType.User, PrincipalName = "auditor" };

        var first = (await WithUnitOfWorkAsync(() => _access.CreateAsync(input))).Items;
        var again = (await WithUnitOfWorkAsync(() => _access.CreateAsync(input))).Items;
        var companies = (await WithUnitOfWorkAsync(() => _access.GetCompaniesAsync())).Items;

        first.Count.ShouldBe(companies.Count);
        again.Select(a => a.Id).OrderBy(id => id).ShouldBe(first.Select(a => a.Id).OrderBy(id => id));

        using (SignInAs("AUDITOR"))
        {
            (await WithUnitOfWorkAsync(() => _companies.GetListAsync())).Items.Count.ShouldBe(companies.Count);
        }
    }

    [Fact]
    public async Task The_Last_Access_Of_A_Company_Cannot_Be_Revoked()
    {
        var us = await CompanyIdAsync(SecondCompanyName);
        var rows = (await WithUnitOfWorkAsync(() => _access.GetListAsync(new GetCompanyAccessListInput { CompanyId = us }))).Items;
        rows.Count.ShouldBeGreaterThan(1);

        foreach (var row in rows.Skip(1))
        {
            await WithUnitOfWorkAsync(() => _access.DeleteAsync(row.Id));
        }

        var ex = await Should.ThrowAsync<BusinessException>(() => WithUnitOfWorkAsync(() => _access.DeleteAsync(rows[0].Id)));
        ex.Code.ShouldBe(ErpErrorCodes.Companies.LastCompanyAccess);
    }

    [Fact]
    public async Task A_New_Company_Is_Open_To_The_Administrator_And_Its_Creator()
    {
        using (SignInAs("founder"))
        {
            var company = await WithUnitOfWorkAsync(() => _companies.CreateAsync(new CreateCompanyDto { Name = "Access Test Ltd", DisplayName = "Access Test" }));

            (await WithUnitOfWorkAsync(() => _companies.GetListAsync())).Items.Select(c => c.Id).ShouldContain(company.Id);

            var rows = (await WithUnitOfWorkAsync(() => _access.GetListAsync(new GetCompanyAccessListInput { CompanyId = company.Id }))).Items;
            rows.Select(r => (r.PrincipalType, r.PrincipalName)).OrderBy(r => r.PrincipalType).ThenBy(r => r.PrincipalName).ShouldBe(
            [
                (CompanyAccessPrincipalType.User, "ADMIN"),
                (CompanyAccessPrincipalType.User, "FOUNDER"),
                (CompanyAccessPrincipalType.Role, "ADMIN"),
            ]);
        }
    }

    private async Task<Guid> CompanyIdAsync(string name) =>
        (await WithUnitOfWorkAsync(() => _access.GetCompaniesAsync())).Items.Single(c => c.Name == name).Id;

    private IDisposable SignInAs(string userName, params string[] roles)
    {
        var claims = new[]
            {
                new Claim(AbpClaimTypes.UserId, Guid.NewGuid().ToString()),
                new Claim(AbpClaimTypes.UserName, userName),
            }
            .Concat(roles.Select(r => new Claim(AbpClaimTypes.Role, r)));

        return GetRequiredService<ICurrentPrincipalAccessor>().Change(new ClaimsPrincipal(new ClaimsIdentity(claims, "test")));
    }
}
