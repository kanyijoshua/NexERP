using System;
using ABPmicroservice.Erp.Companies;
using ABPmicroservice.Erp.Documents;
using Volo.Abp;

namespace ABPmicroservice.Erp.Workflows;

/// <summary>
/// The approval state of one record of a table that has no approval status of its own: a customer,
/// an item, a G/L account. A workflow that applies to a table approves records through this row, so
/// the approval engine treats any record the way it treats a document.
/// </summary>
public class RecordApproval : CompanyAggregateRoot, IApprovalDocument
{
    /// <summary>The table's registered name, e.g. "Customer".</summary>
    public string TableName { get; private set; }

    public Guid RecordId { get; private set; }

    /// <summary>The record's number, code or name, as the approval requests show it.</summary>
    public string No { get; private set; }

    public DocumentStatus Status { get; private set; }

    public decimal ApprovalAmount { get; private set; }

    public bool HasLines => true;

    protected RecordApproval() { }

    public RecordApproval(Guid id, string tableName, Guid recordId)
        : base(id)
    {
        TableName = Check.NotNullOrWhiteSpace(tableName, nameof(tableName), ErpDomainConsts.MaxEntityNameLength);
        RecordId = recordId;
        Status = DocumentStatus.Open;
    }

    /// <summary>What the request shows and is measured by, read from the record each time it is sent.</summary>
    public void Describe(string no, decimal amount)
    {
        No = Check.Length(no.IsNullOrWhiteSpace() ? RecordId.ToString() : no.Trim(), nameof(no), ErpDomainConsts.MaxNoLength * 4);
        ApprovalAmount = amount;
    }

    public void SendForApproval() => Status = DocumentStatus.PendingApproval;

    public void Release() => Status = DocumentStatus.Released;

    public void Reopen() => Status = DocumentStatus.Open;
}
