using ABPmicroservice.Erp.Localization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Localization;

namespace ABPmicroservice.Erp.Permissions;

public partial class ErpPermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var erpGroup = context.AddGroup(ErpPermissions.GroupName, L("Permission:Erp"));

        AddCrud(
            erpGroup,
            ErpPermissions.Items.Default,
            ErpPermissions.Items.Create,
            ErpPermissions.Items.Update,
            ErpPermissions.Items.Delete,
            "Items"
        );
        AddCrud(
            erpGroup,
            ErpPermissions.ItemCategories.Default,
            ErpPermissions.ItemCategories.Create,
            ErpPermissions.ItemCategories.Update,
            ErpPermissions.ItemCategories.Delete,
            "ItemCategories"
        );
        AddCrud(
            erpGroup,
            ErpPermissions.UnitsOfMeasure.Default,
            ErpPermissions.UnitsOfMeasure.Create,
            ErpPermissions.UnitsOfMeasure.Update,
            ErpPermissions.UnitsOfMeasure.Delete,
            "UnitsOfMeasure"
        );
        AddCrud(
            erpGroup,
            ErpPermissions.Customers.Default,
            ErpPermissions.Customers.Create,
            ErpPermissions.Customers.Update,
            ErpPermissions.Customers.Delete,
            "Customers"
        );
        AddCrud(
            erpGroup,
            ErpPermissions.Vendors.Default,
            ErpPermissions.Vendors.Create,
            ErpPermissions.Vendors.Update,
            ErpPermissions.Vendors.Delete,
            "Vendors"
        );
        AddCrud(
            erpGroup,
            ErpPermissions.GLAccounts.Default,
            ErpPermissions.GLAccounts.Create,
            ErpPermissions.GLAccounts.Update,
            ErpPermissions.GLAccounts.Delete,
            "GLAccounts"
        );

        erpGroup.AddPermission(ErpPermissions.GLEntries.Default, L("Permission:Erp:GLEntries"));

        var sales = erpGroup.AddPermission(
            ErpPermissions.SalesDocuments.Default,
            L("Permission:Erp:SalesDocuments")
        );
        sales.AddChild(ErpPermissions.SalesDocuments.Create, L("Permission:Erp:SalesDocuments:Create"));
        sales.AddChild(ErpPermissions.SalesDocuments.Update, L("Permission:Erp:SalesDocuments:Update"));
        sales.AddChild(ErpPermissions.SalesDocuments.Delete, L("Permission:Erp:SalesDocuments:Delete"));
        sales.AddChild(ErpPermissions.SalesDocuments.Post, L("Permission:Erp:SalesDocuments:Post"));

        var purchase = erpGroup.AddPermission(
            ErpPermissions.PurchaseDocuments.Default,
            L("Permission:Erp:PurchaseDocuments")
        );
        purchase.AddChild(
            ErpPermissions.PurchaseDocuments.Create,
            L("Permission:Erp:PurchaseDocuments:Create")
        );
        purchase.AddChild(
            ErpPermissions.PurchaseDocuments.Update,
            L("Permission:Erp:PurchaseDocuments:Update")
        );
        purchase.AddChild(
            ErpPermissions.PurchaseDocuments.Delete,
            L("Permission:Erp:PurchaseDocuments:Delete")
        );
        purchase.AddChild(
            ErpPermissions.PurchaseDocuments.Post,
            L("Permission:Erp:PurchaseDocuments:Post")
        );

        var procPlans = erpGroup.AddPermission(
            ErpPermissions.ProcurementPlans.Default,
            L("Permission:Erp:ProcurementPlans")
        );
        procPlans.AddChild(ErpPermissions.ProcurementPlans.Create, L("Permission:Erp:ProcurementPlans:Create"));
        procPlans.AddChild(ErpPermissions.ProcurementPlans.Update, L("Permission:Erp:ProcurementPlans:Update"));
        procPlans.AddChild(ErpPermissions.ProcurementPlans.Delete, L("Permission:Erp:ProcurementPlans:Delete"));
        procPlans.AddChild(ErpPermissions.ProcurementPlans.Approve, L("Permission:Erp:ProcurementPlans:Approve"));

        var requisitions = erpGroup.AddPermission(
            ErpPermissions.PurchaseRequisitions.Default,
            L("Permission:Erp:PurchaseRequisitions")
        );
        requisitions.AddChild(ErpPermissions.PurchaseRequisitions.Create, L("Permission:Erp:PurchaseRequisitions:Create"));
        requisitions.AddChild(ErpPermissions.PurchaseRequisitions.Update, L("Permission:Erp:PurchaseRequisitions:Update"));
        requisitions.AddChild(ErpPermissions.PurchaseRequisitions.Delete, L("Permission:Erp:PurchaseRequisitions:Delete"));
        requisitions.AddChild(ErpPermissions.PurchaseRequisitions.Release, L("Permission:Erp:PurchaseRequisitions:Release"));
        requisitions.AddChild(ErpPermissions.PurchaseRequisitions.Convert, L("Permission:Erp:PurchaseRequisitions:Convert"));

        var tenders = erpGroup.AddPermission(
            ErpPermissions.Tenders.Default,
            L("Permission:Erp:Tenders")
        );
        tenders.AddChild(ErpPermissions.Tenders.Create, L("Permission:Erp:Tenders:Create"));
        tenders.AddChild(ErpPermissions.Tenders.Update, L("Permission:Erp:Tenders:Update"));
        tenders.AddChild(ErpPermissions.Tenders.Delete, L("Permission:Erp:Tenders:Delete"));
        tenders.AddChild(ErpPermissions.Tenders.Release, L("Permission:Erp:Tenders:Release"));
        tenders.AddChild(ErpPermissions.Tenders.Evaluate, L("Permission:Erp:Tenders:Evaluate"));
        tenders.AddChild(ErpPermissions.Tenders.Award, L("Permission:Erp:Tenders:Award"));

        AddCrud(
            erpGroup,
            ErpPermissions.Dimensions.Default,
            ErpPermissions.Dimensions.Create,
            ErpPermissions.Dimensions.Update,
            ErpPermissions.Dimensions.Delete,
            "Dimensions"
        );

        var journals = erpGroup.AddPermission(ErpPermissions.Journals.Default, L("Permission:Erp:Journals"));
        journals.AddChild(ErpPermissions.Journals.Create, L("Permission:Erp:Journals:Create"));
        journals.AddChild(ErpPermissions.Journals.Update, L("Permission:Erp:Journals:Update"));
        journals.AddChild(ErpPermissions.Journals.Delete, L("Permission:Erp:Journals:Delete"));
        journals.AddChild(ErpPermissions.Journals.Post, L("Permission:Erp:Journals:Post"));
        journals.AddChild(ErpPermissions.Journals.Manage, L("Permission:Erp:Journals:Manage"));

        var registers = erpGroup.AddPermission(ErpPermissions.GLRegisters.Default, L("Permission:Erp:GLRegisters"));
        registers.AddChild(ErpPermissions.GLRegisters.Reverse, L("Permission:Erp:GLRegisters:Reverse"));

        var schedules = erpGroup.AddPermission(
            ErpPermissions.AccountSchedules.Default,
            L("Permission:Erp:AccountSchedules")
        );
        schedules.AddChild(ErpPermissions.AccountSchedules.Manage, L("Permission:Erp:AccountSchedules:Manage"));

        var dataExport = erpGroup.AddPermission(ErpPermissions.DataExport.Default, L("Permission:Erp:DataExport"));
        dataExport.AddChild(
            ErpPermissions.DataExport.ManageTemplates,
            L("Permission:Erp:DataExport:ManageTemplates")
        );

        var webServices = erpGroup.AddPermission(ErpPermissions.WebServices.Default, L("Permission:Erp:WebServices"));
        webServices.AddChild(ErpPermissions.WebServices.Manage, L("Permission:Erp:WebServices:Manage"));

        var webhooks = erpGroup.AddPermission(ErpPermissions.Webhooks.Default, L("Permission:Erp:Webhooks"));
        webhooks.AddChild(ErpPermissions.Webhooks.Manage, L("Permission:Erp:Webhooks:Manage"));

        erpGroup.AddPermission(ErpPermissions.Integration.Default, L("Permission:Erp:Integration"));

        var workflows = erpGroup.AddPermission(ErpPermissions.Workflows.Default, L("Permission:Erp:Workflows"));
        workflows.AddChild(ErpPermissions.Workflows.Manage, L("Permission:Erp:Workflows:Manage"));
        workflows.AddChild(ErpPermissions.Workflows.Approve, L("Permission:Erp:Workflows:Approve"));

        var rapidStart = erpGroup.AddPermission(ErpPermissions.RapidStart.Default, L("Permission:Erp:RapidStart"));
        rapidStart.AddChild(ErpPermissions.RapidStart.Manage, L("Permission:Erp:RapidStart:Manage"));
        rapidStart.AddChild(ErpPermissions.RapidStart.Import, L("Permission:Erp:RapidStart:Import"));
        rapidStart.AddChild(ErpPermissions.RapidStart.Export, L("Permission:Erp:RapidStart:Export"));
        rapidStart.AddChild(ErpPermissions.RapidStart.Apply, L("Permission:Erp:RapidStart:Apply"));

        var reports = erpGroup.AddPermission(ErpPermissions.Reports.Default, L("Permission:Erp:Reports"));
        reports.AddChild(ErpPermissions.Reports.ExportExcel, L("Permission:Erp:Reports:ExportExcel"));

        var modules = erpGroup.AddPermission(ErpPermissions.Modules.Default, L("Permission:Erp:Modules"));
        modules.AddChild(ErpPermissions.Modules.Manage, L("Permission:Erp:Modules:Manage"));

        erpGroup.AddPermission(ErpPermissions.Theme.Default, L("Permission:Erp:Theme"));
        erpGroup.AddPermission(ErpPermissions.Profiles.Default, L("Permission:Erp:Profiles"));

        var companies = erpGroup.AddPermission(ErpPermissions.Companies.Default, L("Permission:Erp:Companies"));
        companies.AddChild(ErpPermissions.Companies.Create, L("Permission:Erp:Companies:Create"));
        companies.AddChild(ErpPermissions.Companies.Update, L("Permission:Erp:Companies:Update"));
        companies.AddChild(ErpPermissions.Companies.Delete, L("Permission:Erp:Companies:Delete"));
        companies.AddChild(ErpPermissions.Companies.Copy, L("Permission:Erp:Companies:Copy"));
        companies.AddChild(ErpPermissions.Companies.ManageAccess, L("Permission:Erp:Companies:ManageAccess"));

        var kanban = erpGroup.AddPermission(ErpPermissions.Kanban.Default, L("Permission:Erp:Kanban"));
        kanban.AddChild(ErpPermissions.Kanban.Manage, L("Permission:Erp:Kanban:Manage"));

        var chatter = erpGroup.AddPermission(ErpPermissions.Chatter.Default, L("Permission:Erp:Chatter"));
        chatter.AddChild(ErpPermissions.Chatter.Create, L("Permission:Erp:Chatter:Create"));

        var reportLayouts = erpGroup.AddPermission(ErpPermissions.ReportLayouts.Default, L("Permission:Erp:ReportLayouts"));
        reportLayouts.AddChild(ErpPermissions.ReportLayouts.Manage, L("Permission:Erp:ReportLayouts:Manage"));

        AddCrud(
            erpGroup,
            ErpPermissions.NoSeries.Default,
            ErpPermissions.NoSeries.Create,
            ErpPermissions.NoSeries.Update,
            ErpPermissions.NoSeries.Delete,
            "NoSeries"
        );
        AddCrud(
            erpGroup,
            ErpPermissions.ApprovalUserSetup.Default,
            ErpPermissions.ApprovalUserSetup.Create,
            ErpPermissions.ApprovalUserSetup.Update,
            ErpPermissions.ApprovalUserSetup.Delete,
            "ApprovalUserSetup"
        );

        AddCrud(
            erpGroup,
            ErpPermissions.PostingSetup.Default,
            ErpPermissions.PostingSetup.Create,
            ErpPermissions.PostingSetup.Update,
            ErpPermissions.PostingSetup.Delete,
            "PostingSetup"
        );

        AddCrud(
            erpGroup,
            ErpPermissions.FinanceSetup.Default,
            ErpPermissions.FinanceSetup.Create,
            ErpPermissions.FinanceSetup.Update,
            ErpPermissions.FinanceSetup.Delete,
            "FinanceSetup"
        );

        AddCrud(
            erpGroup,
            ErpPermissions.BankAccounts.Default,
            ErpPermissions.BankAccounts.Create,
            ErpPermissions.BankAccounts.Update,
            ErpPermissions.BankAccounts.Delete,
            "BankAccounts"
        );

        AddCrud(
            erpGroup,
            ErpPermissions.Locations.Default,
            ErpPermissions.Locations.Create,
            ErpPermissions.Locations.Update,
            ErpPermissions.Locations.Delete,
            "Locations"
        );

        AddCrud(
            erpGroup,
            ErpPermissions.SalespeoplePurchasers.Default,
            ErpPermissions.SalespeoplePurchasers.Create,
            ErpPermissions.SalespeoplePurchasers.Update,
            ErpPermissions.SalespeoplePurchasers.Delete,
            "SalespeoplePurchasers"
        );

        AddCrud(
            erpGroup,
            ErpPermissions.Employees.Default,
            ErpPermissions.Employees.Create,
            ErpPermissions.Employees.Update,
            ErpPermissions.Employees.Delete,
            "Employees"
        );

        AddCrud(
            erpGroup,
            ErpPermissions.HumanResourcesSetup.Default,
            ErpPermissions.HumanResourcesSetup.Create,
            ErpPermissions.HumanResourcesSetup.Update,
            ErpPermissions.HumanResourcesSetup.Delete,
            "HumanResourcesSetup"
        );

        erpGroup.AddPermission(ErpPermissions.VatEntries.Default, L("Permission:Erp:VatEntries"));

        var periodic = erpGroup.AddPermission(ErpPermissions.PeriodicActivities.Default, L("Permission:Erp:PeriodicActivities"));
        periodic.AddChild(ErpPermissions.PeriodicActivities.AdjustExchangeRates, L("Permission:Erp:PeriodicActivities:AdjustExchangeRates"));
        periodic.AddChild(ErpPermissions.PeriodicActivities.SettleVat, L("Permission:Erp:PeriodicActivities:SettleVat"));

        var inventorySetup = erpGroup.AddPermission(ErpPermissions.InventorySetup.Default, L("Permission:Erp:InventorySetup"));
        inventorySetup.AddChild(ErpPermissions.InventorySetup.Update, L("Permission:Erp:InventorySetup:Update"));

        var glSetup = erpGroup.AddPermission(ErpPermissions.GeneralLedgerSetup.Default, L("Permission:Erp:GeneralLedgerSetup"));
        glSetup.AddChild(ErpPermissions.GeneralLedgerSetup.Update, L("Permission:Erp:GeneralLedgerSetup:Update"));

        var salesSetup = erpGroup.AddPermission(ErpPermissions.SalesSetup.Default, L("Permission:Erp:SalesSetup"));
        salesSetup.AddChild(ErpPermissions.SalesSetup.Update, L("Permission:Erp:SalesSetup:Update"));

        var purchaseSetup = erpGroup.AddPermission(ErpPermissions.PurchaseSetup.Default, L("Permission:Erp:PurchaseSetup"));
        purchaseSetup.AddChild(ErpPermissions.PurchaseSetup.Update, L("Permission:Erp:PurchaseSetup:Update"));

        var jobQueue = erpGroup.AddPermission(ErpPermissions.JobQueue.Default, L("Permission:Erp:JobQueue"));
        jobQueue.AddChild(ErpPermissions.JobQueue.Manage, L("Permission:Erp:JobQueue:Manage"));
        jobQueue.AddChild(ErpPermissions.JobQueue.Execute, L("Permission:Erp:JobQueue:Execute"));

        var leaveMgmt = erpGroup.AddPermission(ErpPermissions.LeaveManagement.Default, L("Permission:Erp:LeaveManagement"));
        leaveMgmt.AddChild(ErpPermissions.LeaveManagement.Create, L("Permission:Erp:LeaveManagement:Create"));
        leaveMgmt.AddChild(ErpPermissions.LeaveManagement.Update, L("Permission:Erp:LeaveManagement:Update"));
        leaveMgmt.AddChild(ErpPermissions.LeaveManagement.Delete, L("Permission:Erp:LeaveManagement:Delete"));
        leaveMgmt.AddChild(ErpPermissions.LeaveManagement.Approve, L("Permission:Erp:LeaveManagement:Approve"));
        leaveMgmt.AddChild(ErpPermissions.LeaveManagement.Post, L("Permission:Erp:LeaveManagement:Post"));

        var itemCharges = erpGroup.AddPermission(ErpPermissions.ItemCharges.Default, L("Permission:Erp:ItemCharges"));
        itemCharges.AddChild(ErpPermissions.ItemCharges.Create, L("Permission:Erp:ItemCharges:Create"));
        itemCharges.AddChild(ErpPermissions.ItemCharges.Update, L("Permission:Erp:ItemCharges:Update"));
        itemCharges.AddChild(ErpPermissions.ItemCharges.Delete, L("Permission:Erp:ItemCharges:Delete"));
        itemCharges.AddChild(ErpPermissions.ItemCharges.Assign, L("Permission:Erp:ItemCharges:Assign"));

        var docEmailing = erpGroup.AddPermission(ErpPermissions.DocumentEmailing.Default, L("Permission:Erp:DocumentEmailing"));
        docEmailing.AddChild(ErpPermissions.DocumentEmailing.ManageTemplates, L("Permission:Erp:DocumentEmailing:ManageTemplates"));
        docEmailing.AddChild(ErpPermissions.DocumentEmailing.Send, L("Permission:Erp:DocumentEmailing:Send"));

        var changeLog = erpGroup.AddPermission(ErpPermissions.ChangeLog.Default, L("Permission:Erp:ChangeLog"));
        changeLog.AddChild(ErpPermissions.ChangeLog.Manage, L("Permission:Erp:ChangeLog:Manage"));

        DefineBaseTables(erpGroup);
        DefineFinanceOperations(erpGroup);
        DefineWarehouse(erpGroup);
        DefineFinanceCompletion(erpGroup);
        DefineOperationsApps(erpGroup);

        AddCrud(erpGroup, ErpPermissions.Pensions.Default, ErpPermissions.Pensions.Create, ErpPermissions.Pensions.Update, ErpPermissions.Pensions.Delete, "Pensions");
        erpGroup.GetPermissionOrNull(ErpPermissions.Pensions.Default).AddChild(ErpPermissions.Pensions.Post, L("Permission:Erp:Pensions:Post"));
        AddCrud(erpGroup, ErpPermissions.PensionSetup.Default, ErpPermissions.PensionSetup.Create, ErpPermissions.PensionSetup.Update, ErpPermissions.PensionSetup.Delete, "PensionSetup");

        AddCrud(erpGroup, ErpPermissions.Academics.Default, ErpPermissions.Academics.Create, ErpPermissions.Academics.Update, ErpPermissions.Academics.Delete, "Academics");
        erpGroup.GetPermissionOrNull(ErpPermissions.Academics.Default).AddChild(ErpPermissions.Academics.Post, L("Permission:Erp:Academics:Post"));
        AddCrud(erpGroup, ErpPermissions.AcademicSetup.Default, ErpPermissions.AcademicSetup.Create, ErpPermissions.AcademicSetup.Update, ErpPermissions.AcademicSetup.Delete, "AcademicSetup");

        AddCrud(erpGroup, ErpPermissions.PaymentVouchers.Default, ErpPermissions.PaymentVouchers.Create, ErpPermissions.PaymentVouchers.Update, ErpPermissions.PaymentVouchers.Delete, "PaymentVouchers");
        erpGroup.GetPermissionOrNull(ErpPermissions.PaymentVouchers.Default).AddChild(ErpPermissions.PaymentVouchers.Post, L("Permission:Erp:PaymentVouchers:Post"));
        AddCrud(erpGroup, ErpPermissions.PaymentVoucherSetup.Default, ErpPermissions.PaymentVoucherSetup.Create, ErpPermissions.PaymentVoucherSetup.Update, ErpPermissions.PaymentVoucherSetup.Delete, "PaymentVoucherSetup");

        AddCrud(erpGroup, ErpPermissions.Payroll.Default, ErpPermissions.Payroll.Create, ErpPermissions.Payroll.Update, ErpPermissions.Payroll.Delete, "Payroll");
        erpGroup.AddPermission(ErpPermissions.ItemJournals.Default, L("Permission:Erp:ItemJournals"))
            .AddChild(ErpPermissions.ItemJournals.Post, L("Permission:Erp:ItemJournals:Post"));
        var transfers = erpGroup.AddPermission(ErpPermissions.TransferOrders.Default, L("Permission:Erp:TransferOrders"));
        transfers.AddChild(ErpPermissions.TransferOrders.Create, L("Permission:Erp:TransferOrders:Create"));
        transfers.AddChild(ErpPermissions.TransferOrders.Update, L("Permission:Erp:TransferOrders:Update"));
        transfers.AddChild(ErpPermissions.TransferOrders.Delete, L("Permission:Erp:TransferOrders:Delete"));
        transfers.AddChild(ErpPermissions.TransferOrders.Post, L("Permission:Erp:TransferOrders:Post"));
        AddCrud(erpGroup, ErpPermissions.PriceLists.Default, ErpPermissions.PriceLists.Create, ErpPermissions.PriceLists.Update, ErpPermissions.PriceLists.Delete, "PriceLists");
        erpGroup.GetPermissionOrNull(ErpPermissions.Payroll.Default).AddChild(ErpPermissions.Payroll.Post, L("Permission:Erp:Payroll:Post"));
        AddCrud(erpGroup, ErpPermissions.PayrollSetup.Default, ErpPermissions.PayrollSetup.Create, ErpPermissions.PayrollSetup.Update, ErpPermissions.PayrollSetup.Delete, "PayrollSetup");

        var attachments = erpGroup.AddPermission(ErpPermissions.Attachments.Default, L("Permission:Erp:Attachments"));
        attachments.AddChild(ErpPermissions.Attachments.Create, L("Permission:Erp:Attachments:Create"));
        attachments.AddChild(ErpPermissions.Attachments.Delete, L("Permission:Erp:Attachments:Delete"));
    }

    private static void AddCrud(
        PermissionGroupDefinition group,
        string defaultPermission,
        string create,
        string update,
        string delete,
        string name
    )
    {
        var permission = group.AddPermission(defaultPermission, L($"Permission:Erp:{name}"));
        permission.AddChild(create, L($"Permission:Erp:{name}:Create"));
        permission.AddChild(update, L($"Permission:Erp:{name}:Update"));
        permission.AddChild(delete, L($"Permission:Erp:{name}:Delete"));
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<ErpResource>(name);
    }
}
