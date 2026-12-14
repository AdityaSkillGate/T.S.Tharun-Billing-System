using System.ComponentModel.DataAnnotations;
using AdityaPos.Core.Entities.Catalogue;
using AdityaPos.Core.Entities.Common;
using AdityaPos.Core.Entities.Organization;
using AdityaPos.Core.Enums;

namespace AdityaPos.Core.Entities.Inventory;

public class BranchStock : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid? CompanyId { get; set; }
    public Guid BranchId { get; set; }
    public Guid? ProductId { get; set; }
    public Guid ProductVariantId { get; set; }
    public decimal CurrentStock { get; set; } = 0.00m;
    public decimal AllocatedStock { get; set; } = 0.00m; // Reserved for open orders/held bills
    public decimal AvailableStock => CurrentStock - AllocatedStock;
    public decimal MinStockLevel { get; set; } = 0.00m;
    public decimal MaxStockLevel { get; set; } = 0.00m;
    public decimal ReorderPoint { get; set; } = 0.00m;
    public DateTime LastStockMovementAt { get; set; } = DateTime.UtcNow;
    public int Version { get; set; } = 1;

    public Company? Company { get; set; }
    public Branch? Branch { get; set; }
    public Product? Product { get; set; }
    public ProductVariant? ProductVariant { get; set; }
}

public class StockTransaction : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid? CompanyId { get; set; }
    public Guid BranchId { get; set; }
    public Guid? ProductId { get; set; }
    public Guid ProductVariantId { get; set; }
    public StockTransactionType TransactionType { get; set; } = StockTransactionType.OpeningStock;
    public decimal QuantityBefore { get; set; } = 0.00m;
    public decimal QuantityIn { get; set; } = 0.00m;
    public decimal QuantityOut { get; set; } = 0.00m;
    public decimal BalanceAfter { get; set; } = 0.00m;
    public decimal QuantityAfter { get; set; } = 0.00m;
    public string? SourceDocumentType { get; set; } // e.g. "Sale", "PurchaseReceipt", "StockAdjustment", "SaleReturn", "PurchaseReturn", "OpeningStock"
    public Guid? SourceDocumentId { get; set; }
    public string? SourceDocumentNumber { get; set; } // e.g. "TSTP-SKL/2026-27/0001", "PO-2026-001"
    public string? ReferenceDocument { get; set; } // e.g. "OPENING-STOCK-JOB-...", "PO-2026-001", "TRF-2026-001"
    public Guid? UserId { get; set; }
    public DateTime TransactionDate { get; set; } = DateTime.UtcNow;
    public string? Reason { get; set; }
    public string? Notes { get; set; }

    public Company? Company { get; set; }
    public Branch? Branch { get; set; }
    public Product? Product { get; set; }
    public ProductVariant? ProductVariant { get; set; }
}

public class StockAdjustment : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid BranchId { get; set; }
    public string AdjustmentNumber { get; set; } = string.Empty;
    public DateTime AdjustmentDate { get; set; } = DateTime.UtcNow;
    public StockAdjustmentReason Reason { get; set; } = StockAdjustmentReason.StockCountCorrection;
    public string? Notes { get; set; }
    public bool IsApproved { get; set; } = true;
    public Guid? ApprovedByUserId { get; set; }
    public DateTime? ApprovedAt { get; set; }

    public Branch? Branch { get; set; }
    public ICollection<StockAdjustmentItem> Items { get; set; } = new List<StockAdjustmentItem>();
}

public class StockAdjustmentItem : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid StockAdjustmentId { get; set; }
    public Guid ProductVariantId { get; set; }
    public StockAdjustmentType AdjustmentType { get; set; } = StockAdjustmentType.Increase;
    public decimal Quantity { get; set; } = 0.00m;
    public decimal UnitCost { get; set; } = 0.00m;
    public decimal? SellingPrice { get; set; }
    public bool IsSellingPriceGstInclusive { get; set; } = true;
    public decimal? EffectiveSellingPrice { get; set; }
    public string? Notes { get; set; }

    public StockAdjustment? StockAdjustment { get; set; }
    public ProductVariant? ProductVariant { get; set; }
}

public class StockTransfer : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid SourceBranchId { get; set; }
    public Guid DestinationBranchId { get; set; }
    public Guid? SourceCompanyId { get; set; }
    public Guid? DestinationCompanyId { get; set; }
    public TransferType TransferType { get; set; } = TransferType.SameCompany;

    public string TransferNumber { get; set; } = string.Empty;
    public string? DeliveryChallanNumber { get; set; }
    public DateTime TransferDate { get; set; } = DateTime.UtcNow;
    public StockTransferStatus Status { get; set; } = StockTransferStatus.Draft;

    // Requested stage
    public DateTime? RequestedAt { get; set; }
    public Guid? RequestedByUserId { get; set; }

    // Approval stage
    public DateTime? ApprovedAt { get; set; }
    public Guid? ApprovedByUserId { get; set; }

    // Rejection stage
    public DateTime? RejectedAt { get; set; }
    public Guid? RejectedByUserId { get; set; }
    public string? RejectionReason { get; set; }

    // Dispatch stage
    public DateTime? DispatchedAt { get; set; }
    public Guid? DispatchedByUserId { get; set; }
    public string? VehicleNumber { get; set; }
    public string? TransportMode { get; set; }
    public string? DriverName { get; set; }
    public string? DriverPhone { get; set; }

    // Receive stage
    public DateTime? ReceivedAt { get; set; }
    public Guid? ReceivedByUserId { get; set; }

    // Discrepancy & Resolution
    public bool HasDiscrepancy { get; set; } = false;
    public DiscrepancyStatus DiscrepancyStatus { get; set; } = DiscrepancyStatus.None;
    public string? DiscrepancyResolutionNotes { get; set; }
    public Guid? ResolvedByUserId { get; set; }
    public DateTime? ResolvedAt { get; set; }

    // Cancellation
    public DateTime? CancelledAt { get; set; }
    public Guid? CancelledByUserId { get; set; }
    public string? CancellationReason { get; set; }

    // Inter-company statutory controls
    public bool IsInterCompanyStatutoryPosted { get; set; } = false;
    public string? InterCompanyBlockReason { get; set; }

    public string? Notes { get; set; }

    [ConcurrencyCheck]
    public long Version { get; set; } = 1;

    public Branch? SourceBranch { get; set; }
    public Branch? DestinationBranch { get; set; }
    public Company? SourceCompany { get; set; }
    public Company? DestinationCompany { get; set; }
    public ICollection<StockTransferItem> Items { get; set; } = new List<StockTransferItem>();
}

public class StockTransferItem : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid StockTransferId { get; set; }
    public Guid ProductVariantId { get; set; }
    public decimal QuantityRequested { get; set; } = 0.00m;
    public decimal QuantityDispatched { get; set; } = 0.00m;
    public decimal QuantityReceived { get; set; } = 0.00m;
    public decimal QuantityInTransit { get; set; } = 0.00m;
    public decimal QuantityDamaged { get; set; } = 0.00m;
    public decimal QuantityMissing { get; set; } = 0.00m;
    public decimal UnitCost { get; set; } = 0.00m;
    public DiscrepancyReason DiscrepancyReason { get; set; } = DiscrepancyReason.None;
    public string? DiscrepancyNotes { get; set; }
    public bool IsDiscrepancyResolved { get; set; } = false;

    public StockTransfer? StockTransfer { get; set; }
    public ProductVariant? ProductVariant { get; set; }
}

public class StockCount : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid BranchId { get; set; }
    public string CountNumber { get; set; } = string.Empty;
    public DateTime CountDate { get; set; } = DateTime.UtcNow;
    public StockCountStatus Status { get; set; } = StockCountStatus.Draft;
    public DateTime? CompletedAt { get; set; }
    public Guid? CompletedByUserId { get; set; }
    public string? Notes { get; set; }

    public Branch? Branch { get; set; }
    public ICollection<StockCountItem> Items { get; set; } = new List<StockCountItem>();
}

public class StockCountItem : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid StockCountId { get; set; }
    public Guid ProductVariantId { get; set; }
    public decimal SystemStock { get; set; } = 0.00m;
    public decimal PhysicalStock { get; set; } = 0.00m;
    public decimal Discrepancy => PhysicalStock - SystemStock;
    public bool IsReconciled { get; set; } = false;

    public StockCount? StockCount { get; set; }
    public ProductVariant? ProductVariant { get; set; }
}

public class StockAlert : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid BranchId { get; set; }
    public Guid ProductVariantId { get; set; }
    public StockAlertType AlertType { get; set; } = StockAlertType.LowStock;
    public decimal CurrentStock { get; set; } = 0.00m;
    public decimal ThresholdStock { get; set; } = 0.00m;
    public bool IsResolved { get; set; } = false;
    public DateTime? ResolvedAt { get; set; }

    public Branch? Branch { get; set; }
    public ProductVariant? ProductVariant { get; set; }
}
