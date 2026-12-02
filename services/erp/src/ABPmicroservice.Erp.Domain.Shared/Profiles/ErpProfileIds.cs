namespace ABPmicroservice.Erp.Profiles;

/// <summary>
/// The profiles (roles) a user can work as: each one
/// opens a role center with its own navigation bar.
/// </summary>
public static class ErpProfileIds
{
    public const string BusinessManager = "BUSINESS_MANAGER";
    public const string Accountant = "ACCOUNTANT";
    public const string SalesOrderProcessor = "SALES_ORDER_PROCESSOR";
    public const string PurchasingAgent = "PURCHASING_AGENT";
    public const string HumanResourcesManager = "HR_MANAGER";
    public const string Administrator = "ADMINISTRATOR";
    public const string President = "PRESIDENT";
    public const string AccountingManager = "ACCOUNTING_MANAGER";
    public const string Bookkeeper = "BOOKKEEPER";
    public const string SalesRelationshipManager = "SALES_RELATIONSHIP_MANAGER";
    public const string InventoryManager = "INVENTORY_MANAGER";
    public const string WarehouseWorker = "WAREHOUSE_WORKER";
    public const string ShippingAndReceiving = "SHIPPING_RECEIVING";
    public const string ProductionPlanner = "PRODUCTION_PLANNER";
    public const string ShopSupervisor = "SHOP_SUPERVISOR";
    public const string MachineOperator = "MACHINE_OPERATOR";
    public const string ProjectManager = "PROJECT_MANAGER";
    public const string TeamMember = "TEAM_MEMBER";
    public const string ServiceDispatcher = "SERVICE_DISPATCHER";
    public const string ServiceTechnician = "SERVICE_TECHNICIAN";
    public const string SecurityAdministrator = "SECURITY_ADMINISTRATOR";
    public const string PayrollAdministrator = "PAYROLL_ADMINISTRATOR";
    public const string PensionAdministrator = "PENSION_ADMINISTRATOR";
    public const string AcademicRegistrar = "ACADEMIC_REGISTRAR";
    public const string StoreManager = "STORE_MANAGER";
    public const string OperationsManager = "OPERATIONS_MANAGER";

    /// <summary>The profile of a user who has neither chosen one nor been given one through a role.</summary>
    public const string Default = BusinessManager;
}
