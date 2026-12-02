using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ABPmicroservice.Erp.Exporting;
using ABPmicroservice.Erp.Permissions;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Users;

namespace ABPmicroservice.Erp.Workflows;

/// <summary>
/// Sends, withdraws and shows the approval of a record of any table a record workflow applies to.
/// The caller needs the right to read the table; the approvers act on the request as on any other.
/// </summary>
[Authorize]
public class RecordApprovalAppService : ErpAppService, IRecordApprovalAppService
{
    private readonly IRepository<ApprovalEntry, Guid> _entryRepository;
    private readonly ApprovalsManager _approvalsManager;
    private readonly ErpEntityRegistry _entities;

    public RecordApprovalAppService(
        IRepository<ApprovalEntry, Guid> entryRepository,
        ApprovalsManager approvalsManager,
        ErpEntityRegistry entities
    )
    {
        _entryRepository = entryRepository;
        _approvalsManager = approvalsManager;
        _entities = entities;
    }

    public async Task<RecordApprovalDto> GetAsync(string tableName, Guid recordId)
    {
        var name = await CheckTableAsync(tableName);
        return await DescribeAsync(name, recordId);
    }

    public async Task<RecordApprovalDto> SendRequestAsync(RecordApprovalInput input)
    {
        var name = await CheckTableAsync(input.TableName);
        await _approvalsManager.SendRecordApprovalRequestAsync(name, input.RecordId, CurrentUser.GetId());
        await SaveAsync();
        return await DescribeAsync(name, input.RecordId);
    }

    public async Task<RecordApprovalDto> CancelRequestAsync(RecordApprovalInput input)
    {
        var name = await CheckTableAsync(input.TableName);
        await _approvalsManager.CancelRecordApprovalRequestAsync(name, input.RecordId, CurrentUser.GetId());
        await SaveAsync();
        return await DescribeAsync(name, input.RecordId);
    }

    // The answer reads the request back, so what was just written has to be in the database first.
    private Task SaveAsync() => UnitOfWorkManager.Current?.SaveChangesAsync() ?? Task.CompletedTask;

    /// <summary>The table's registered name, once the caller is known to be allowed to read it.</summary>
    private async Task<string> CheckTableAsync(string tableName)
    {
        var definition = _entities.Find(tableName)
            ?? throw new BusinessException(ErpErrorCodes.Exporting.UnknownEntity).WithData("entityName", tableName ?? string.Empty);

        var permission = ErpEntityPermissions.Find(definition.Name)
            ?? throw new BusinessException(ErpErrorCodes.Exporting.UnknownEntity).WithData("entityName", definition.Name);

        await AuthorizationService.CheckAsync(permission);
        return definition.Name;
    }

    private async Task<RecordApprovalDto> DescribeAsync(string tableName, Guid recordId)
    {
        var approval = await _approvalsManager.FindRecordApprovalAsync(tableName, recordId);
        var entries = approval == null
            ? new List<ApprovalEntry>()
            : (await _entryRepository.GetListAsync(e => e.DocumentKind == ApprovalDocumentKind.Record && e.DocumentId == approval.Id))
                .OrderByDescending(e => e.CreationTime)
                .ThenBy(e => e.SequenceNo)
                .ToList();

        return new RecordApprovalDto
        {
            TableName = tableName,
            RecordId = recordId,
            HasWorkflow = await _approvalsManager.HasRecordWorkflowAsync(tableName),
            Status = approval?.Status,
            Entries = ObjectMapper.Map<List<ApprovalEntry>, List<ApprovalEntryDto>>(entries),
        };
    }
}
