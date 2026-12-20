using AdityaPos.Core.Enums;

namespace AdityaPos.Core.DTOs;

public class BranchStockDto
{
    public Guid Id { get; set; }
    public Guid? CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public Guid BranchId { get; set; }
    public string BranchName { get; set; } = string.Empty;
    public string BranchCode { get; set; } = string.Empty;
    public Guid? ProductId { get; set; }
    public Guid ProductVariantId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string? AliasName { get; set; }
    public string ProductCode { get; set; } = string.Empty;
    public string VariantName { get; set; } = string.Empty;
    public string SKU { get; set; } = string.Empty;
    public string? Barcode { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string BrandName { get; set; } = string.Empty;
    public string UnitName { get; set; } = string.Empty;
    public decimal CurrentStock { get; set; }
    public decimal AllocatedStock { get; set; }
    public decimal AvailableStock { get; set; }
    public decimal MinStockLevel { get; set; }
    public decimal MaxStockLevel { get; set; }
    public decimal ReorderPoint { get; set; }
    public decimal PurchasePrice { get; set; }
    public decimal SellingPrice { get; set; }
    public decimal StockValue { get; set; }
    public string Status { get; set; } = "Healthy";
    public DateTime LastStockMovementAt { get; set; }
}

public class StockTransactionDto
{
    public Guid Id { get; set; }
    public Guid? CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public Guid BranchId { get; set; }
    public string BranchName { get; set; } = string.Empty;
    public Guid? ProductId { get; set; }
    public Guid ProductVariantId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string VariantName { get; set; } = string.Empty;
    public string SKU { get; set; } = string.Empty;
    public StockTransactionType TransactionType { get; set; }
    public string TransactionTypeName { get; set; } = string.Empty;
    public decimal QuantityBefore { get; set; }
    public decimal QuantityIn { get; set; }
    public decimal QuantityOut { get; set; }
    public decimal BalanceAfter { get; set; }
    public decimal QuantityAfter { get; set; }
    public string? SourceDocumentType { get; set; }
    public Guid? SourceDocumentId { get; set; }
    public string? SourceDocumentNumber { get; set; }
    public string? ReferenceDocument { get; set; }
    public Guid? UserId { get; set; }
    public string? Reason { get; set; }
    public string? Notes { get; set; }
    public DateTime TransactionDate { get; set; }
}

public class ConsolidatedProductStockDto
{
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string? AliasName { get; set; }
    public string ProductCode { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string BrandName { get; set; } = string.Empty;
    public Guid ProductVariantId { get; set; }
    public string VariantName { get; set; } = string.Empty;
    public string SKU { get; set; } = string.Empty;
    public string? Barcode { get; set; }
    public string UnitName { get; set; } = string.Empty;
    public decimal PurchasePrice { get; set; }
    public decimal SellingPrice { get; set; }
    public decimal TaxRatePercentage { get; set; } = 18.00m;
    public decimal ReorderLevel { get; set; }
    public decimal TotalAvailableStock { get; set; }
    public decimal TotalCurrentStock { get; set; }
    public decimal TotalStockValue { get; set; }
    public List<BranchStockItemDto> BranchStocks { get; set; } = new();
}

public class BranchStockItemDto
{
    public Guid BranchId { get; set; }
    public string BranchName { get; set; } = string.Empty;
    public string BranchCode { get; set; } = string.Empty;
    public Guid? CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public decimal CurrentStock { get; set; }
    public decimal AllocatedStock { get; set; }
    public decimal AvailableStock { get; set; }
    public decimal MinStockLevel { get; set; }
    public decimal StockValue { get; set; }
    public string Status { get; set; } = "Healthy";
    public DateTime LastStockMovementAt { get; set; }
}

public class InventorySummaryDto
{
    public int TotalDistinctProducts { get; set; }
    public int TotalDistinctVariants { get; set; }
    public decimal TotalStockQuantity { get; set; }
    public decimal TotalStockValue { get; set; }
    public int LowStockCount { get; set; }
    public int OutOfStockCount { get; set; }
    public int HealthyStockCount { get; set; }
    public List<BranchInventorySummaryDto> BranchSummaries { get; set; } = new();
    public List<CompanyInventorySummaryDto> CompanySummaries { get; set; } = new();
}

public class BranchInventorySummaryDto
{
    public Guid BranchId { get; set; }
    public string BranchName { get; set; } = string.Empty;
    public string BranchCode { get; set; } = string.Empty;
    public Guid? CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public decimal TotalStockQuantity { get; set; }
    public decimal TotalStockValue { get; set; }
    public int DistinctVariantCount { get; set; }
    public int LowStockCount { get; set; }
    public int OutOfStockCount { get; set; }
}

public class CompanyInventorySummaryDto
{
    public Guid CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string CompanyGstin { get; set; } = string.Empty;
    public decimal TotalStockQuantity { get; set; }
    public decimal TotalStockValue { get; set; }
    public int DistinctVariantCount { get; set; }
    public int LowStockCount { get; set; }
    public int OutOfStockCount { get; set; }
}

public class CreateStockAdjustmentRequest
{
    public Guid BranchId { get; set; }
    public StockAdjustmentReason Reason { get; set; } = StockAdjustmentReason.StockCountCorrection;
    public string? Notes { get; set; }
    public List<StockAdjustmentItemRequest> Items { get; set; } = new();
}

public class StockAdjustmentItemRequest
{
    public Guid ProductVariantId { get; set; }
    public StockAdjustmentType AdjustmentType { get; set; } = StockAdjustmentType.Increase;
    public decimal Quantity { get; set; }
    public decimal UnitCost { get; set; }
    public decimal? SellingPrice { get; set; }
    public bool IsSellingPriceGstInclusive { get; set; } = true;
    public string? Notes { get; set; }
}

public class StockAdjustmentDto
{
    public Guid Id { get; set; }
    public Guid BranchId { get; set; }
    public string BranchName { get; set; } = string.Empty;
    public string AdjustmentNumber { get; set; } = string.Empty;
    public DateTime AdjustmentDate { get; set; }
    public StockAdjustmentReason Reason { get; set; }
    public string ReasonName { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public bool IsApproved { get; set; }
    public List<StockAdjustmentItemDto> Items { get; set; } = new();
}

public class StockAdjustmentItemDto
{
    public Guid Id { get; set; }
    public Guid ProductVariantId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string SKU { get; set; } = string.Empty;
    public StockAdjustmentType AdjustmentType { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitCost { get; set; }
    public decimal? SellingPrice { get; set; }
    public bool IsSellingPriceGstInclusive { get; set; } = true;
    public decimal? EffectiveSellingPrice { get; set; }
    public string? Notes { get; set; }
}

public class CreateStockTransferRequest
{
    public Guid SourceBranchId { get; set; }
    public Guid DestinationBranchId { get; set; }
    public string? Notes { get; set; }
    public List<StockTransferItemRequest> Items { get; set; } = new();
}

public class StockTransferItemRequest
{
    public Guid ProductVariantId { get; set; }
    public decimal Quantity { get; set; }
}

public class DispatchStockTransferRequest
{
    public List<DispatchStockTransferItemRequest>? Items { get; set; }
    public string? VehicleNumber { get; set; }
    public string? TransportMode { get; set; }
    public string? DriverName { get; set; }
    public string? DriverPhone { get; set; }
    public string? Notes { get; set; }
}

public class DispatchStockTransferItemRequest
{
    public Guid ProductVariantId { get; set; }
    public decimal QuantityDispatched { get; set; }
}

public class ReceiveStockTransferRequest
{
    public List<ReceiveStockTransferItemRequest> Items { get; set; } = new();
    public string? Notes { get; set; }
}

public class ReceiveStockTransferItemRequest
{
    public Guid ProductVariantId { get; set; }
    public decimal ReceivedQuantity { get; set; }
    public decimal DamagedQuantity { get; set; } = 0.00m;
    public decimal MissingQuantity { get; set; } = 0.00m;
    public DiscrepancyReason DiscrepancyReason { get; set; } = DiscrepancyReason.None;
    public string? DiscrepancyNotes { get; set; }
}

public class ResolveTransferDiscrepancyRequest
{
    public DiscrepancyResolutionAction Action { get; set; } = DiscrepancyResolutionAction.WriteOffAsLoss;
    public string ResolutionNotes { get; set; } = string.Empty;
}

public class CancelStockTransferRequest
{
    public string Reason { get; set; } = string.Empty;
}

public class RejectStockTransferRequest
{
    public string Reason { get; set; } = string.Empty;
}

public class StockTransferDto
{
    public Guid Id { get; set; }
    public Guid SourceBranchId { get; set; }
    public string SourceBranchName { get; set; } = string.Empty;
    public string SourceBranchCode { get; set; } = string.Empty;
    public Guid? SourceCompanyId { get; set; }
    public string SourceCompanyName { get; set; } = string.Empty;
    public string SourceCompanyGstin { get; set; } = string.Empty;

    public Guid DestinationBranchId { get; set; }
    public string DestinationBranchName { get; set; } = string.Empty;
    public string DestinationBranchCode { get; set; } = string.Empty;
    public Guid? DestinationCompanyId { get; set; }
    public string DestinationCompanyName { get; set; } = string.Empty;
    public string DestinationCompanyGstin { get; set; } = string.Empty;

    public TransferType TransferType { get; set; } = TransferType.SameCompany;
    public string TransferTypeName => TransferType.ToString();

    public string TransferNumber { get; set; } = string.Empty;
    public string? DeliveryChallanNumber { get; set; }
    public DateTime TransferDate { get; set; }
    public StockTransferStatus Status { get; set; }
    public string StatusName => Status.ToString();

    // Lifecycle
    public DateTime? RequestedAt { get; set; }
    public Guid? RequestedByUserId { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public Guid? ApprovedByUserId { get; set; }
    public DateTime? RejectedAt { get; set; }
    public Guid? RejectedByUserId { get; set; }
    public string? RejectionReason { get; set; }
    public DateTime? DispatchedAt { get; set; }
    public Guid? DispatchedByUserId { get; set; }
    public string? VehicleNumber { get; set; }
    public string? TransportMode { get; set; }
    public string? DriverName { get; set; }
    public string? DriverPhone { get; set; }
    public DateTime? ReceivedAt { get; set; }
    public Guid? ReceivedByUserId { get; set; }

    // Discrepancy
    public bool HasDiscrepancy { get; set; }
    public DiscrepancyStatus DiscrepancyStatus { get; set; }
    public string DiscrepancyStatusName => DiscrepancyStatus.ToString();
    public string? DiscrepancyResolutionNotes { get; set; }
    public Guid? ResolvedByUserId { get; set; }
    public DateTime? ResolvedAt { get; set; }

    // Cancellation
    public DateTime? CancelledAt { get; set; }
    public Guid? CancelledByUserId { get; set; }
    public string? CancellationReason { get; set; }

    // Inter-company statutory
    public bool IsInterCompanyStatutoryPosted { get; set; }
    public string? InterCompanyBlockReason { get; set; }

    public string? Notes { get; set; }
    public decimal TotalQuantityRequested { get; set; }
    public decimal TotalQuantityDispatched { get; set; }
    public decimal TotalQuantityReceived { get; set; }
    public decimal TotalQuantityInTransit { get; set; }
    public decimal TotalQuantityDiscrepancy { get; set; }
    public decimal TotalTransferValue { get; set; }

    public List<StockTransferItemDto> Items { get; set; } = new();
}

public class StockTransferItemDto
{
    public Guid Id { get; set; }
    public Guid ProductVariantId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string VariantName { get; set; } = string.Empty;
    public string SKU { get; set; } = string.Empty;
    public string? Barcode { get; set; }
    public string UnitName { get; set; } = string.Empty;
    public decimal AvailableSourceStock { get; set; }
    public decimal QuantityRequested { get; set; }
    public decimal QuantityDispatched { get; set; }
    public decimal QuantityReceived { get; set; }
    public decimal QuantityInTransit { get; set; }
    public decimal QuantityDamaged { get; set; }
    public decimal QuantityMissing { get; set; }
    public decimal UnitCost { get; set; }
    public decimal LineValue { get; set; }
    public DiscrepancyReason DiscrepancyReason { get; set; }
    public string DiscrepancyReasonName => DiscrepancyReason.ToString();
    public string? DiscrepancyNotes { get; set; }
    public bool IsDiscrepancyResolved { get; set; }
}

public class StockTransferDocumentDto
{
    public Guid TransferId { get; set; }
    public string TransferNumber { get; set; } = string.Empty;
    public string DeliveryChallanNumber { get; set; } = string.Empty;
    public DateTime DocumentDate { get; set; }
    public TransferType TransferType { get; set; }
    public string DocumentTitle { get; set; } = "DELIVERY CHALLAN / STOCK TRANSFER NOTE";
    public string RuleReference { get; set; } = "Goods Movement under Rule 55 of CGST Rules, 2017";
    public string StatutoryWarning { get; set; } = string.Empty;

    // Sender details
    public string SenderCompanyName { get; set; } = string.Empty;
    public string SenderGSTIN { get; set; } = string.Empty;
    public string SenderBranchName { get; set; } = string.Empty;
    public string SenderBranchCode { get; set; } = string.Empty;
    public string SenderAddress { get; set; } = string.Empty;
    public string SenderState { get; set; } = "Tamil Nadu";
    public string SenderStateCode { get; set; } = "33";
    public string? SenderPhone { get; set; }

    // Recipient details
    public string RecipientCompanyName { get; set; } = string.Empty;
    public string RecipientGSTIN { get; set; } = string.Empty;
    public string RecipientBranchName { get; set; } = string.Empty;
    public string RecipientBranchCode { get; set; } = string.Empty;
    public string RecipientAddress { get; set; } = string.Empty;
    public string RecipientState { get; set; } = "Tamil Nadu";
    public string RecipientStateCode { get; set; } = "33";
    public string? RecipientPhone { get; set; }

    // Transport details
    public string? VehicleNumber { get; set; }
    public string? TransportMode { get; set; }
    public string? DriverName { get; set; }
    public string? DriverPhone { get; set; }
    public DateTime? DispatchedAt { get; set; }
    public DateTime? ReceivedAt { get; set; }

    public string Status { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public string DeclarationText { get; set; } = "Certified that this goods movement is an internal stock transfer between branches of the same business entity and is not a supply for sale. No GST is payable on this movement.";

    public List<StockTransferDocumentLineDto> Lines { get; set; } = new();
    public decimal TotalQuantity { get; set; }
    public decimal TotalValue { get; set; }
}

public class StockTransferDocumentLineDto
{
    public int SNo { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string VariantName { get; set; } = string.Empty;
    public string SKU { get; set; } = string.Empty;
    public string? HsnCode { get; set; }
    public string UnitName { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal Rate { get; set; }
    public decimal Amount { get; set; }
}

public class InTransitItemReportDto
{
    public Guid TransferId { get; set; }
    public string TransferNumber { get; set; } = string.Empty;
    public string DeliveryChallanNumber { get; set; } = string.Empty;
    public DateTime DispatchedAt { get; set; }
    public string SourceBranchName { get; set; } = string.Empty;
    public string SourceBranchCode { get; set; } = string.Empty;
    public string DestinationBranchName { get; set; } = string.Empty;
    public string DestinationBranchCode { get; set; } = string.Empty;
    public string CompanyName { get; set; } = string.Empty;
    public TransferType TransferType { get; set; }
    public Guid ProductVariantId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string SKU { get; set; } = string.Empty;
    public string UnitName { get; set; } = string.Empty;
    public decimal QuantityDispatched { get; set; }
    public decimal QuantityInTransit { get; set; }
    public decimal EstimatedValue { get; set; }
    public int DaysInTransit { get; set; }
}

public class TransferDiscrepancyReportDto
{
    public Guid TransferId { get; set; }
    public string TransferNumber { get; set; } = string.Empty;
    public DateTime TransferDate { get; set; }
    public string SourceBranchName { get; set; } = string.Empty;
    public string DestinationBranchName { get; set; } = string.Empty;
    public Guid ProductVariantId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string SKU { get; set; } = string.Empty;
    public decimal QuantityDispatched { get; set; }
    public decimal QuantityReceived { get; set; }
    public decimal QuantityDamaged { get; set; }
    public decimal QuantityMissing { get; set; }
    public DiscrepancyReason DiscrepancyReason { get; set; }
    public string DiscrepancyReasonName => DiscrepancyReason.ToString();
    public string? DiscrepancyNotes { get; set; }
    public DiscrepancyStatus DiscrepancyStatus { get; set; }
    public string DiscrepancyStatusName => DiscrepancyStatus.ToString();
    public decimal DiscrepancyLossValue { get; set; }
}

public class CreateStockCountRequest
{
    public Guid BranchId { get; set; }
    public string? Notes { get; set; }
    public List<StockCountItemRequest> Items { get; set; } = new();
}

public class StockCountItemRequest
{
    public Guid ProductVariantId { get; set; }
    public decimal PhysicalStock { get; set; }
}

public class StockCountDto
{
    public Guid Id { get; set; }
    public Guid BranchId { get; set; }
    public string BranchName { get; set; } = string.Empty;
    public string CountNumber { get; set; } = string.Empty;
    public DateTime CountDate { get; set; }
    public StockCountStatus Status { get; set; }
    public string StatusName { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public List<StockCountItemDto> Items { get; set; } = new();
}

public class StockCountItemDto
{
    public Guid Id { get; set; }
    public Guid ProductVariantId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string SKU { get; set; } = string.Empty;
    public decimal SystemStock { get; set; }
    public decimal PhysicalStock { get; set; }
    public decimal Discrepancy { get; set; }
    public bool IsReconciled { get; set; }
}

public class StockAlertDto
{
    public Guid Id { get; set; }
    public Guid BranchId { get; set; }
    public string BranchName { get; set; } = string.Empty;
    public Guid ProductVariantId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string SKU { get; set; } = string.Empty;
    public StockAlertType AlertType { get; set; }
    public string AlertTypeName { get; set; } = string.Empty;
    public decimal CurrentStock { get; set; }
    public decimal ThresholdStock { get; set; }
    public bool IsResolved { get; set; }
}
