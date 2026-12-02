using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Distributed;
using Volo.Abp;
using Volo.Abp.Caching;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.Users;

namespace ABPmicroservice.Erp.Companies;

[Serializable]
public class CompanyAccessCacheItem
{
    public const string CacheKey = "all";

    public List<CompanyAccessCacheEntry> Entries { get; set; } = new();
}

[Serializable]
public class CompanyAccessCacheEntry
{
    public Guid CompanyId { get; set; }
    public CompanyAccessPrincipalType PrincipalType { get; set; }
    public string PrincipalName { get; set; }
}

/// <summary>
/// Decides which companies the signed-in user may open, and grants and revokes that access.
/// Work without a signed-in user (seeding, background jobs, machine clients) is not limited:
/// it is authorized by its own permissions, not by a person's company access.
/// </summary>
public class CompanyAccessManager : DomainService
{
    /// <summary>The user and role created by the identity seeding; both get every company.</summary>
    public const string AdministratorName = "admin";

    private readonly IRepository<CompanyAccess, Guid> _accessRepository;
    private readonly IRepository<Company, Guid> _companyRepository;
    private readonly IDistributedCache<CompanyAccessCacheItem> _cache;
    private readonly ICurrentUser _currentUser;

    public CompanyAccessManager(
        IRepository<CompanyAccess, Guid> accessRepository,
        IRepository<Company, Guid> companyRepository,
        IDistributedCache<CompanyAccessCacheItem> cache,
        ICurrentUser currentUser
    )
    {
        _accessRepository = accessRepository;
        _companyRepository = companyRepository;
        _cache = cache;
        _currentUser = currentUser;
    }

    /// <summary>The companies the current user may open, or null when no user is signed in (no limit).</summary>
    public async Task<HashSet<Guid>> GetAccessibleCompanyIdsAsync()
    {
        if (!_currentUser.IsAuthenticated)
        {
            return null;
        }

        var userName = _currentUser.UserName.IsNullOrWhiteSpace() ? null : _currentUser.UserName.Trim().ToUpperInvariant();
        var roles = new HashSet<string>(
            (_currentUser.Roles ?? []).Where(r => !r.IsNullOrWhiteSpace()).Select(r => r.Trim().ToUpperInvariant())
        );

        var entries = await GetEntriesAsync();
        return entries
            .Where(e => e.PrincipalType == CompanyAccessPrincipalType.User
                ? e.PrincipalName == userName
                : roles.Contains(e.PrincipalName))
            .Select(e => e.CompanyId)
            .ToHashSet();
    }

    public async Task<bool> CanAccessAsync(Guid companyId)
    {
        var accessible = await GetAccessibleCompanyIdsAsync();
        return accessible == null || accessible.Contains(companyId);
    }

    /// <summary>Grants a company to a user or role; granting what is already granted returns the existing row.</summary>
    public async Task<CompanyAccess> GrantAsync(Guid companyId, CompanyAccessPrincipalType principalType, string principalName)
    {
        if (!await _companyRepository.AnyAsync(c => c.Id == companyId))
        {
            throw new BusinessException(ErpErrorCodes.Companies.CompanyNotFound).WithData("CompanyId", companyId);
        }

        var name = CompanyAccess.Normalize(principalName);
        var existing = await _accessRepository.FirstOrDefaultAsync(a =>
            a.CompanyId == companyId && a.PrincipalType == principalType && a.PrincipalName == name
        );
        if (existing != null)
        {
            return existing;
        }

        var access = await _accessRepository.InsertAsync(
            new CompanyAccess(GuidGenerator.Create(), CurrentTenant.Id, companyId, principalType, name),
            autoSave: true
        );
        await InvalidateAsync();
        return access;
    }

    /// <summary>
    /// The access a new company starts with: the administrator user and role, and whoever made it,
    /// so the person creating a company can open it straight away.
    /// </summary>
    public async Task GrantDefaultsAsync(Guid companyId)
    {
        await GrantAsync(companyId, CompanyAccessPrincipalType.User, AdministratorName);
        await GrantAsync(companyId, CompanyAccessPrincipalType.Role, AdministratorName);

        if (!_currentUser.UserName.IsNullOrWhiteSpace())
        {
            await GrantAsync(companyId, CompanyAccessPrincipalType.User, _currentUser.UserName);
        }
    }

    /// <summary>Removes one access row. The last one of a company is kept, or nobody could open it.</summary>
    public async Task RevokeAsync(Guid id)
    {
        var access = await _accessRepository.GetAsync(id);
        if (await _accessRepository.CountAsync(a => a.CompanyId == access.CompanyId) <= 1)
        {
            var company = await _companyRepository.FindAsync(access.CompanyId);
            throw new BusinessException(ErpErrorCodes.Companies.LastCompanyAccess).WithData("Name", company?.Name ?? "");
        }

        await _accessRepository.DeleteAsync(access, autoSave: true);
        await InvalidateAsync();
    }

    public Task InvalidateAsync() => _cache.RemoveAsync(CompanyAccessCacheItem.CacheKey);

    // The cache is tenant-aware: ABP prefixes the key with the current tenant id.
    private async Task<List<CompanyAccessCacheEntry>> GetEntriesAsync()
    {
        var item = await _cache.GetOrAddAsync(
            CompanyAccessCacheItem.CacheKey,
            async () => new CompanyAccessCacheItem
            {
                Entries = (await _accessRepository.GetListAsync())
                    .Select(a => new CompanyAccessCacheEntry
                    {
                        CompanyId = a.CompanyId,
                        PrincipalType = a.PrincipalType,
                        PrincipalName = a.PrincipalName,
                    })
                    .ToList(),
            },
            () => new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10) }
        );

        return item.Entries;
    }
}
