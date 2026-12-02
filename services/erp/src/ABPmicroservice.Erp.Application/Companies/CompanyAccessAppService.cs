using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ABPmicroservice.Erp.Permissions;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Repositories;

namespace ABPmicroservice.Erp.Companies;

/// <summary>
/// Who may open which company. Managing it is not limited by the manager's own company access:
/// they see and grant every company of the tenant.
/// </summary>
[Authorize(ErpPermissions.Companies.ManageAccess)]
public class CompanyAccessAppService : ErpAppService, ICompanyAccessAppService
{
    private readonly IRepository<CompanyAccess, Guid> _accessRepository;
    private readonly IRepository<Company, Guid> _companyRepository;
    private readonly CompanyAccessManager _accessManager;
    private readonly CompanyResolver _companyResolver;

    public CompanyAccessAppService(
        IRepository<CompanyAccess, Guid> accessRepository,
        IRepository<Company, Guid> companyRepository,
        CompanyAccessManager accessManager,
        CompanyResolver companyResolver
    )
    {
        _accessRepository = accessRepository;
        _companyRepository = companyRepository;
        _accessManager = accessManager;
        _companyResolver = companyResolver;
    }

    public async Task<ListResultDto<CompanyAccessDto>> GetListAsync(GetCompanyAccessListInput input)
    {
        var rows = await _accessRepository.GetListAsync(a => input.CompanyId == null || a.CompanyId == input.CompanyId);
        var names = await CompanyNamesAsync();

        return new ListResultDto<CompanyAccessDto>(
            rows.Select(r => ToDto(r, names))
                .OrderBy(r => r.CompanyName)
                .ThenBy(r => r.PrincipalType)
                .ThenBy(r => r.PrincipalName)
                .ToList()
        );
    }

    public async Task<ListResultDto<CompanyAccessCompanyDto>> GetCompaniesAsync()
    {
        var companies = await _companyRepository.GetListAsync();
        return new ListResultDto<CompanyAccessCompanyDto>(
            companies
                .OrderByDescending(c => c.IsDefault)
                .ThenBy(c => c.Name)
                .Select(c => new CompanyAccessCompanyDto { Id = c.Id, Name = c.Name, IsDefault = c.IsDefault })
                .ToList()
        );
    }

    public async Task<ListResultDto<CompanyAccessDto>> CreateAsync(CreateCompanyAccessDto input)
    {
        var companyIds = input.CompanyId.HasValue
            ? [input.CompanyId.Value]
            : (await _companyRepository.GetListAsync()).Select(c => c.Id).ToList();

        var granted = new List<CompanyAccess>();
        foreach (var companyId in companyIds)
        {
            granted.Add(await _accessManager.GrantAsync(companyId, input.PrincipalType, input.PrincipalName));
        }

        await _companyResolver.InvalidateAsync();
        var names = await CompanyNamesAsync();
        return new ListResultDto<CompanyAccessDto>(granted.Select(g => ToDto(g, names)).ToList());
    }

    public async Task DeleteAsync(Guid id)
    {
        await _accessManager.RevokeAsync(id);
        await _companyResolver.InvalidateAsync();
    }

    private async Task<Dictionary<Guid, string>> CompanyNamesAsync() =>
        (await _companyRepository.GetListAsync()).ToDictionary(c => c.Id, c => c.Name);

    private static CompanyAccessDto ToDto(CompanyAccess access, IReadOnlyDictionary<Guid, string> names) =>
        new()
        {
            Id = access.Id,
            CompanyId = access.CompanyId,
            CompanyName = names.GetValueOrDefault(access.CompanyId),
            PrincipalType = access.PrincipalType,
            PrincipalName = access.PrincipalName,
            CreationTime = access.CreationTime,
        };
}
