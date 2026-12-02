using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using ABPmicroservice.Erp.Documents;
using ABPmicroservice.Erp.Sales;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Security.Claims;
using Xunit;

namespace ABPmicroservice.Erp.Workflows;

/// <summary>
/// A workflow can apply to the records of any table: here customers, approved by "boss" for the
/// test principal ("admin").
/// </summary>
public class RecordApproval_Tests : ErpApplicationTestBase
{
    private static readonly Guid Sender = Guid.Parse("2e701e62-0953-4dd3-910b-dc6cc93ccb0d");
    private static readonly Guid Boss = Guid.NewGuid();

    private readonly IWorkflowAppService _workflows;
    private readonly IRecordApprovalAppService _records;
    private readonly IApprovalEntryAppService _approvals;
    private readonly IApprovalUserSetupAppService _userSetups;
    private readonly ICustomerAppService _customers;

    public RecordApproval_Tests()
    {
        _workflows = GetRequiredService<IWorkflowAppService>();
        _records = GetRequiredService<IRecordApprovalAppService>();
        _approvals = GetRequiredService<IApprovalEntryAppService>();
        _userSetups = GetRequiredService<IApprovalUserSetupAppService>();
        _customers = GetRequiredService<ICustomerAppService>();
    }

    [Fact]
    public async Task Every_Table_Of_The_Switched_On_Modules_Can_Be_Chosen()
    {
        var tables = (await InCompanyAsync(DefaultCompanyName, () => _workflows.GetApprovalTablesAsync())).Items;

        tables.ShouldContain(t => t.Name == "Customer");
        tables.ShouldContain(t => t.Name == "GLAccount");
        tables.ShouldContain(t => t.Name == "PensionMember");
        tables.Count.ShouldBeGreaterThan(100);
        tables.ShouldAllBe(t => !t.Area.Contains(':'));
    }

    [Fact]
    public async Task A_Record_Workflow_Needs_A_Real_Table()
    {
        await InCompanyAsync(DefaultCompanyName, async () =>
        {
            (await Should.ThrowAsync<BusinessException>(() => _workflows.CreateAsync(NewWorkflow("CUST-A", null)))).Code
                .ShouldBe(ErpErrorCodes.Approvals.WorkflowTableRequired);
            (await Should.ThrowAsync<BusinessException>(() => _workflows.CreateAsync(NewWorkflow("CUST-B", "NoSuchTable")))).Code
                .ShouldBe(ErpErrorCodes.Exporting.UnknownEntity);

            var created = await _workflows.CreateAsync(NewWorkflow("CUST-C", "customer"));
            created.TableName.ShouldBe("Customer");
            created.Category.ShouldBe("RECORD");

            var copy = await _workflows.CopyAsync(created.Id, new CopyWorkflowDto { Code = "CUST-D" });
            copy.TableName.ShouldBe("Customer");
        });
    }

    [Fact]
    public async Task A_Record_Is_Approved_Through_The_Workflow_Of_Its_Table()
    {
        await InCompanyAsync(DefaultCompanyName, async () =>
        {
            var customer = await _customers.GetByNoAsync("C00010");
            var input = new RecordApprovalInput { TableName = "Customer", RecordId = customer.Id };

            // No workflow on the table yet: nothing to ask.
            var before = await _records.GetAsync("Customer", customer.Id);
            before.HasWorkflow.ShouldBeFalse();
            before.Status.ShouldBeNull();

            await SetUpAsync();
            (await _records.GetAsync("Customer", customer.Id)).HasWorkflow.ShouldBeTrue();

            var sent = await _records.SendRequestAsync(input);
            sent.Status.ShouldBe(DocumentStatus.PendingApproval);
            sent.Entries.Single().ApproverUserName.ShouldBe("boss");
            sent.Entries.Single().DocumentNo.ShouldBe("C00010");

            (await Should.ThrowAsync<BusinessException>(() => _records.SendRequestAsync(input))).Code
                .ShouldBe(ErpErrorCodes.Approvals.ApprovalAlreadyRequested);

            using (SignInAs(Boss, "boss"))
            {
                var entry = (await _approvals.GetListAsync(new GetApprovalEntriesInput { OnlyMine = true })).Items.Single();
                entry.DocumentKind.ShouldBe(ApprovalDocumentKind.Record);
                await _approvals.ApproveAsync(entry.Id, new ApprovalCommentInput { Comment = "Checked." });
            }

            (await _records.GetAsync("Customer", customer.Id)).Status.ShouldBe(DocumentStatus.Released);

            // An approved record can be sent again, and the request withdrawn.
            (await _records.SendRequestAsync(input)).Status.ShouldBe(DocumentStatus.PendingApproval);
            (await _records.CancelRequestAsync(input)).Status.ShouldBe(DocumentStatus.Open);
        });
    }

    [Fact]
    public async Task A_Workflow_On_Another_Table_Does_Not_Apply()
    {
        await InCompanyAsync(DefaultCompanyName, async () =>
        {
            await SetUpAsync();
            var vendor = await GetRequiredService<Purchasing.IVendorAppService>().GetByNoAsync("V00010");

            (await _records.GetAsync("Vendor", vendor.Id)).HasWorkflow.ShouldBeFalse();
            (await Should.ThrowAsync<BusinessException>(() => _records.SendRequestAsync(new RecordApprovalInput { TableName = "Vendor", RecordId = vendor.Id }))).Code
                .ShouldBe(ErpErrorCodes.Approvals.NoWorkflowApplies);
        });
    }

    private async Task SetUpAsync()
    {
        await _userSetups.CreateAsync(new CreateUpdateApprovalUserSetupDto { UserId = Boss, UserName = "boss", UnlimitedSalesApproval = true });
        await _userSetups.CreateAsync(new CreateUpdateApprovalUserSetupDto { UserId = Sender, UserName = "admin", ApproverUserId = Boss });

        var workflow = await _workflows.CreateAsync(NewWorkflow("CUSTAPW", "Customer"));
        await _workflows.EnableAsync(workflow.Id);
    }

    private static CreateUpdateWorkflowDto NewWorkflow(string code, string tableName) =>
        new()
        {
            Code = code,
            Description = "Customer approval",
            DocumentKind = ApprovalDocumentKind.Record,
            TableName = tableName,
            ApproverLimitType = ApproverLimitType.ApproverChain,
            DueDays = 3,
        };

    private IDisposable SignInAs(Guid userId, string userName)
    {
        return GetRequiredService<ICurrentPrincipalAccessor>().Change(new ClaimsPrincipal(new ClaimsIdentity(
            new[] { new Claim(AbpClaimTypes.UserId, userId.ToString()), new Claim(AbpClaimTypes.UserName, userName) },
            "test"
        )));
    }
}
