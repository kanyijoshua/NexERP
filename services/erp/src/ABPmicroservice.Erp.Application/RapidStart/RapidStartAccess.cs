using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ABPmicroservice.Erp.Exporting;
using ABPmicroservice.Erp.Localization;
using ABPmicroservice.Erp.Modules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Localization;
using Volo.Abp;
using Volo.Abp.DependencyInjection;

namespace ABPmicroservice.Erp.RapidStart;

/// <summary>
/// Who may do what with a table through RapidStart. A package moves data in bulk, so it is held to
/// the same permissions as the screens: staging or exporting a table needs the right to read it,
/// applying to it needs the right to create and change its records. RapidStart's own permissions
/// come on top of these, never instead of them.
/// </summary>
public class RapidStartAccess : ITransientDependency
{
    private readonly IAuthorizationService _authorizationService;
    private readonly ConfigTableRegistry _tables;
    private readonly ErpEntityRegistry _entities;
    private readonly ErpModuleManager _modules;
    private readonly IStringLocalizer<ErpResource> _l;

    public RapidStartAccess(
        IAuthorizationService authorizationService,
        ConfigTableRegistry tables,
        ErpEntityRegistry entities,
        ErpModuleManager modules,
        IStringLocalizer<ErpResource> l
    )
    {
        _authorizationService = authorizationService;
        _tables = tables;
        _entities = entities;
        _modules = modules;
        _l = l;
    }

    public async Task<bool> CanReadAsync(string entityName)
    {
        var permission = ErpEntityPermissions.Find(entityName);
        return permission != null && await _authorizationService.IsGrantedAsync(permission);
    }

    public async Task<bool> CanWriteAsync(string entityName)
    {
        var permissions = ErpEntityPermissions.FindWrite(entityName);
        if (permissions == null)
        {
            return false;
        }

        foreach (var permission in permissions)
        {
            if (!await _authorizationService.IsGrantedAsync(permission))
            {
                return false;
            }
        }

        return true;
    }

    public async Task<ConfigTableProfile> CheckReadAsync(string entityName)
    {
        var profile = _tables.Get(entityName);
        await _authorizationService.CheckAsync(ErpEntityPermissions.Find(profile.Name) ?? NotExportable(profile));
        return profile;
    }

    public async Task<ConfigTableProfile> CheckWriteAsync(string entityName)
    {
        var profile = _tables.Get(entityName);
        foreach (var permission in ErpEntityPermissions.FindWrite(profile.Name) ?? [NotExportable(profile)])
        {
            await _authorizationService.CheckAsync(permission);
        }

        return profile;
    }

    /// <summary>A table that may be imported but has no permission entry is a build error; ErpEntityPermissions_Tests catches it.</summary>
    private static string NotExportable(ConfigTableProfile profile)
    {
        throw new BusinessException(ErpErrorCodes.RapidStart.TableNotImportable).WithData("entityName", profile.Name);
    }

    /// <summary>The tables packages can carry, of the modules switched on, that the caller may read.</summary>
    public async Task<List<ConfigTableInfoDto>> GetCatalogAsync()
    {
        var states = await _modules.GetStatesAsync();
        var result = new List<ConfigTableInfoDto>();

        foreach (var profile in _tables.GetAll())
        {
            if (IsInActiveModule(profile.Definition, states) && await CanReadAsync(profile.Name))
            {
                result.Add(await DescribeAsync(profile));
            }
        }

        return result
            .OrderBy(t => IndexOfArea(t.Area))
            .ThenBy(t => _tables.SortByDependencies(result.Select(r => r.EntityName)).ToList().IndexOf(t.EntityName))
            .ToList();
    }

    /// <summary>
    /// Every table of the modules switched on that the caller may read, importable or not: what a
    /// worksheet line can name. Importable tables keep their area; the others are grouped by module.
    /// </summary>
    public async Task<List<ConfigTableInfoDto>> GetWorksheetCatalogAsync()
    {
        var states = await _modules.GetStatesAsync();
        var result = new List<ConfigTableInfoDto>();

        foreach (var definition in _entities.GetAll())
        {
            if (!IsInActiveModule(definition, states) || !await CanReadAsync(definition.Name))
            {
                continue;
            }

            var profile = _tables.Find(definition.Name);
            result.Add(profile != null ? await DescribeAsync(profile) : Describe(definition));
        }

        return result
            .OrderBy(t => IndexOfArea(t.Area))
            .ThenBy(t => t.AreaDisplayName, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(t => t.DisplayName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    /// <summary>The table's registered name when a worksheet line may name it, else an error.</summary>
    public async Task<string> CheckWorksheetTableAsync(string entityName)
    {
        var definition = _entities.Find(entityName);
        if (definition == null || !IsInActiveModule(definition, await _modules.GetStatesAsync()))
        {
            throw new BusinessException(ErpErrorCodes.Exporting.UnknownEntity).WithData("entityName", entityName ?? string.Empty);
        }

        await _authorizationService.CheckAsync(
            ErpEntityPermissions.Find(definition.Name)
                ?? throw new BusinessException(ErpErrorCodes.Exporting.UnknownEntity).WithData("entityName", definition.Name)
        );
        return definition.Name;
    }

    /// <summary>A table outside any switchable module (shared setup, workflows) is always listed.</summary>
    private static bool IsInActiveModule(ErpEntityDefinition definition, IReadOnlyDictionary<string, bool> states)
    {
        var module = ErpModuleRegistry.ForType(definition.EntityType);
        return module == null || ErpModuleManager.IsEnabledIn(module.Code, states);
    }

    private async Task<ConfigTableInfoDto> DescribeAsync(ConfigTableProfile profile) =>
        new()
        {
            EntityName = profile.Name,
            DisplayName = ErpEntityField.Humanize(profile.Name),
            Area = profile.Area,
            AreaDisplayName = AreaDisplayName(profile.Area),
            KeyFields = profile.KeyFields.ToList(),
            ParentEntity = profile.ParentEntity,
            RelatedTables = profile
                .Relations.Select(r => r.TargetEntity)
                .Where(t => !string.Equals(t, profile.Name, StringComparison.OrdinalIgnoreCase))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList(),
            CanWrite = await CanWriteAsync(profile.Name),
            IsImportable = true,
        };

    private ConfigTableInfoDto Describe(ErpEntityDefinition definition)
    {
        var module = ErpModuleRegistry.ForType(definition.EntityType);
        var area = module == null || module.IsCore ? ConfigTableRegistry.AreaSetup : module.Code;

        return new ConfigTableInfoDto
        {
            EntityName = definition.Name,
            DisplayName = ErpEntityField.Humanize(definition.Name),
            Area = area,
            AreaDisplayName = AreaDisplayName(area),
            IsImportable = false,
        };
    }

    // Areas share their names with modules where they overlap ("Sales"); the rest are humanized.
    private string AreaDisplayName(string area)
    {
        var text = _l["Module:" + area];
        return text.ResourceNotFound ? ErpEntityField.Humanize(area) : text.Value;
    }

    public static List<ConfigFieldInfoDto> DescribeFields(ConfigTableProfile profile)
    {
        return profile
            .ImportableFields.Select(field =>
            {
                var described = ExportFieldMapper.ToDto(field, profile.Definition);
                return new ConfigFieldInfoDto
                {
                    Name = field.Name,
                    DisplayName = field.DisplayName,
                    DataType = described.DataType,
                    EnumValues = described.EnumValues,
                    EnumType = described.EnumType,
                    IsKey = profile.IsKeyField(field.Name),
                    IsRequired = profile.IsRequired(field.Name),
                    MaxLength = field.ClrType == typeof(string) ? profile.MaxLength(field.Name) : null,
                    RelatedTable = profile.FindRelation(field.Name)?.TargetEntity,
                };
            })
            .ToList();
    }

    private static int IndexOfArea(string area)
    {
        var index = ConfigTableRegistry.Areas.ToList().IndexOf(area);
        return index < 0 ? int.MaxValue : index;
    }

    /// <summary>A file sent as base64; anything that does not decode is refused as not a valid file.</summary>
    public static byte[] Decode(UploadFileInput input)
    {
        // Four base64 characters carry three bytes: refuse an oversized file before decoding it.
        if ((input?.ContentBase64?.Length ?? 0) / 4L * 3 > ErpDomainConsts.MaxImportFileBytes)
        {
            throw new BusinessException(ErpErrorCodes.RapidStart.FileTooLarge)
                .WithData("maxSize", ErpDomainConsts.MaxImportFileBytes / (1024 * 1024) + " MB");
        }

        byte[] content;
        try
        {
            content = Convert.FromBase64String(input?.ContentBase64 ?? string.Empty);
        }
        catch (FormatException)
        {
            throw new BusinessException(ErpErrorCodes.RapidStart.FileNotValid);
        }

        ImportFileReader.EnsureSize(content);
        return content;
    }
}
