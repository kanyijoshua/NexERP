namespace ABPmicroservice.Erp.Companies;

/// <summary>Who a company access row is for: one user, or everyone in a role.</summary>
public enum CompanyAccessPrincipalType
{
    User = 0,
    Role = 1,
}
