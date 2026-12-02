using System;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace ABPmicroservice.Erp.Companies;

/// <summary>
/// Lets a user, or everyone in a role, open a company. A signed-in user sees and switches to
/// only the companies granted to their user name or one of their roles. Not company-scoped
/// itself: it decides which company a request may run in.
/// </summary>
public class CompanyAccess : CreationAuditedEntity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }

    public Guid CompanyId { get; private set; }

    public CompanyAccessPrincipalType PrincipalType { get; private set; }

    /// <summary>The user name or role name, stored upper-case so matching ignores case.</summary>
    public string PrincipalName { get; private set; }

    protected CompanyAccess() { }

    public CompanyAccess(Guid id, Guid? tenantId, Guid companyId, CompanyAccessPrincipalType principalType, string principalName)
        : base(id)
    {
        TenantId = tenantId;
        CompanyId = companyId;
        PrincipalType = principalType;
        PrincipalName = Normalize(principalName);
    }

    public static string Normalize(string name) =>
        Check.NotNullOrWhiteSpace(name, nameof(name), ErpDomainConsts.MaxUserNameLength).Trim().ToUpperInvariant();
}
