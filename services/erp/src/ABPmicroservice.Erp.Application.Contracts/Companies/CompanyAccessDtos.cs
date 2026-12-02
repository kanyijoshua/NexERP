using System;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace ABPmicroservice.Erp.Companies;

public class CompanyAccessDto : EntityDto<Guid>
{
    public Guid CompanyId { get; set; }
    public string CompanyName { get; set; }
    public CompanyAccessPrincipalType PrincipalType { get; set; }
    public string PrincipalName { get; set; }
    public DateTime CreationTime { get; set; }
}

/// <summary>A company, as offered on the access page: every company of the tenant, whether or not the caller may open it.</summary>
public class CompanyAccessCompanyDto : EntityDto<Guid>
{
    public string Name { get; set; }
    public bool IsDefault { get; set; }
}

public class GetCompanyAccessListInput
{
    public Guid? CompanyId { get; set; }
}

public class CreateCompanyAccessDto
{
    /// <summary>The company to grant; empty grants every company of the tenant.</summary>
    public Guid? CompanyId { get; set; }

    public CompanyAccessPrincipalType PrincipalType { get; set; }

    [Required]
    [StringLength(ErpDomainConsts.MaxUserNameLength)]
    public string PrincipalName { get; set; }
}

public interface ICompanyAccessAppService : IApplicationService
{
    Task<ListResultDto<CompanyAccessDto>> GetListAsync(GetCompanyAccessListInput input);

    /// <summary>Every company of the tenant, to choose from when granting.</summary>
    Task<ListResultDto<CompanyAccessCompanyDto>> GetCompaniesAsync();

    /// <summary>Grants one company, or every company when none is named. Returns the rows granted.</summary>
    Task<ListResultDto<CompanyAccessDto>> CreateAsync(CreateCompanyAccessDto input);

    Task DeleteAsync(Guid id);
}
