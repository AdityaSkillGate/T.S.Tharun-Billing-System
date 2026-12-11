using AdityaPos.Core.Entities.Catalogue;
using AdityaPos.Core.Enums;

namespace AdityaPos.Infrastructure.Services;

public sealed class BillingLineInput
{
    public ProductVariant Variant { get; init; } = null!;
    public decimal Quantity { get; init; }
    public decimal UnitPrice { get; init; }
    public decimal DiscountPercentage { get; init; }
    public decimal DiscountAmount { get; init; }
    public string? Description { get; init; }
}

public sealed class BillingCalculatedLine
{
    public ProductVariant Variant { get; init; } = null!;
    public string? Description { get; init; }
    public decimal Quantity { get; init; }
    public decimal UnitPrice { get; init; }
    public decimal GrossLine { get; init; }
    public decimal ItemDiscount { get; init; }
    public decimal DiscountPercentage { get; init; }
    public decimal RatePercentage { get; init; }
    public decimal CgstRate { get; init; }
    public decimal SgstRate { get; init; }
    public decimal IgstRate { get; init; }
    public decimal TaxableAmount { get; init; }
    public decimal CgstAmount { get; init; }
    public decimal SgstAmount { get; init; }
    public decimal IgstAmount { get; init; }
    public decimal TotalTaxAmount { get; init; }
    public decimal LineTotal { get; init; }
}

public sealed class BillingCalculationSummary
{
    public List<BillingCalculatedLine> Lines { get; init; } = new();
    public decimal SubTotal { get; init; }
    public decimal ItemDiscountTotal { get; init; }
    public decimal BillDiscountPercentage { get; init; }
    public decimal BillDiscountAmount { get; init; }
    public decimal TotalDiscountAmount { get; init; }
    public decimal TaxableAmount { get; init; }
    public decimal CgstAmount { get; init; }
    public decimal SgstAmount { get; init; }
    public decimal IgstAmount { get; init; }
    public decimal TotalTaxAmount { get; init; }
    public decimal OtherCharges { get; init; }
    public decimal RoundOffAmount { get; init; }
    public decimal GrandTotal { get; init; }
}

/// <summary>
/// Shared GST, discount, other-charges, and round-off calculation engine used identically across Sales Invoices and Estimates.
/// </summary>
public static class BillingCalculationEngine
{
    public static bool ResolveIsInterState(
        string? customerState,
        string? customerGstin,
        string? branchState,
        string? branchStateCode,
        string? companyStateCode)
    {
        if (!string.IsNullOrWhiteSpace(customerGstin) && customerGstin.Trim().Length >= 2)
        {
            var custCode = customerGstin.Trim()[..2];
            var sellerCode = !string.IsNullOrWhiteSpace(branchStateCode)
                ? branchStateCode.Trim()
                : (!string.IsNullOrWhiteSpace(companyStateCode) ? companyStateCode.Trim() : null);
            if (!string.IsNullOrWhiteSpace(sellerCode) && int.TryParse(custCode, out _))
            {
                return !string.Equals(custCode, sellerCode, StringComparison.OrdinalIgnoreCase);
            }
        }

        if (!string.IsNullOrWhiteSpace(customerState) && !string.IsNullOrWhiteSpace(branchState))
        {
            return !string.Equals(customerState.Trim(), branchState.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        return false;
    }

    public static BillingCalculationSummary Calculate(
        IReadOnlyList<BillingLineInput> rawLines,
        DocumentType docType,
        bool isTaxInclusive,
        bool isInterState,
        decimal billDiscountPercentage,
        decimal billDiscountAmount,
        decimal otherCharges = 0m)
    {
        if (rawLines == null || rawLines.Count == 0)
            throw new ArgumentException("At least one item is required.");

        if (otherCharges < 0)
            throw new ArgumentException("Other charges cannot be negative.");

        var prepped = new List<(BillingLineInput Input, decimal UnitPrice, decimal GrossLine, decimal ItemDiscount, decimal LineBase)>();

        foreach (var line in rawLines)
        {
            if (line.Quantity <= 0)
                throw new ArgumentException($"Quantity for product '{line.Variant.VariantName}' must be greater than zero.");

            var unitPrice = line.UnitPrice > 0 ? line.UnitPrice : line.Variant.SellingPrice;
            if (unitPrice < 0)
                throw new ArgumentException($"Rate for product '{line.Variant.VariantName}' cannot be negative.");

            var grossLine = line.Quantity * unitPrice;
            var itemDiscount = line.DiscountAmount > 0
                ? line.DiscountAmount
                : (line.DiscountPercentage > 0 ? Math.Round(grossLine * (line.DiscountPercentage / 100m), 2) : 0m);

            if (itemDiscount < 0)
                throw new ArgumentException($"Item discount for '{line.Variant.VariantName}' cannot be negative.");
            if (itemDiscount > grossLine)
                throw new ArgumentException($"Item discount ({itemDiscount}) cannot exceed gross line total ({grossLine}).");

            prepped.Add((line, unitPrice, grossLine, itemDiscount, grossLine - itemDiscount));
        }

        var eligibleSubtotal = prepped.Sum(p => p.LineBase);
        decimal billDiscount = billDiscountAmount > 0
            ? billDiscountAmount
            : (billDiscountPercentage > 0 ? Math.Round(eligibleSubtotal * (billDiscountPercentage / 100m), 2) : 0m);

        if (billDiscount < 0)
            throw new ArgumentException("Overall discount cannot be negative.");
        if (billDiscount > eligibleSubtotal)
            throw new InvalidOperationException($"Overall discount ({billDiscount}) cannot exceed eligible subtotal ({eligibleSubtotal}).");

        // Proportional bill/overall discount allocation before GST calculation
        var allocatedDiscounts = new decimal[prepped.Count];
        if (eligibleSubtotal > 0 && billDiscount > 0)
        {
            for (int i = 0; i < prepped.Count; i++)
            {
                allocatedDiscounts[i] = Math.Round(billDiscount * (prepped[i].LineBase / eligibleSubtotal), 2);
            }

            var remainder = billDiscount - allocatedDiscounts.Sum();
            if (remainder != 0)
            {
                int largestIndex = 0;
                decimal maxBase = prepped[0].LineBase;
                for (int i = 1; i < prepped.Count; i++)
                {
                    if (prepped[i].LineBase > maxBase)
                    {
                        maxBase = prepped[i].LineBase;
                        largestIndex = i;
                    }
                }
                allocatedDiscounts[largestIndex] += remainder;
            }
        }

        var calculatedLines = new List<BillingCalculatedLine>(prepped.Count);
        decimal subtotal = 0m, totalItemDiscounts = 0m, totalTaxable = 0m;
        decimal totalCgst = 0m, totalSgst = 0m, totalIgst = 0m, totalTax = 0m;

        for (int i = 0; i < prepped.Count; i++)
        {
            var prep = prepped[i];
            var netLine = prep.LineBase - allocatedDiscounts[i];

            decimal ratePercentage = 0m;
            decimal taxable = netLine;
            decimal lineTax = 0m;
            decimal cgstRate = 0m, sgstRate = 0m, igstRate = 0m;
            decimal cgstAmount = 0m, sgstAmount = 0m, igstAmount = 0m;
            decimal lineTotal = netLine;

            if (docType == DocumentType.GstTaxInvoice && prep.Input.Variant.TaxRate != null)
            {
                ratePercentage = prep.Input.Variant.TaxRate.RatePercentage;
                if (isTaxInclusive)
                {
                    taxable = Math.Round(netLine / (1m + (ratePercentage / 100m)), 2);
                    lineTax = netLine - taxable;
                    lineTotal = netLine;
                }
                else
                {
                    taxable = netLine;
                    lineTax = Math.Round(taxable * (ratePercentage / 100m), 2);
                    lineTotal = taxable + lineTax;
                }

                if (isInterState)
                {
                    igstRate = ratePercentage;
                    igstAmount = lineTax;
                }
                else
                {
                    cgstRate = Math.Round(ratePercentage / 2m, 2);
                    sgstRate = ratePercentage - cgstRate;
                    cgstAmount = Math.Round(lineTax / 2m, 2);
                    sgstAmount = lineTax - cgstAmount;
                }
            }

            subtotal += prep.GrossLine;
            totalItemDiscounts += prep.ItemDiscount;
            totalTaxable += taxable;
            totalCgst += cgstAmount;
            totalSgst += sgstAmount;
            totalIgst += igstAmount;
            totalTax += lineTax;

            calculatedLines.Add(new BillingCalculatedLine
            {
                Variant = prep.Input.Variant,
                Description = prep.Input.Description,
                Quantity = prep.Input.Quantity,
                UnitPrice = prep.UnitPrice,
                GrossLine = prep.GrossLine,
                ItemDiscount = prep.ItemDiscount,
                DiscountPercentage = prep.Input.DiscountPercentage,
                RatePercentage = ratePercentage,
                CgstRate = cgstRate,
                SgstRate = sgstRate,
                IgstRate = igstRate,
                TaxableAmount = taxable,
                CgstAmount = cgstAmount,
                SgstAmount = sgstAmount,
                IgstAmount = igstAmount,
                TotalTaxAmount = lineTax,
                LineTotal = lineTotal
            });
        }

        var netBeforeOtherAndRound = (isTaxInclusive || docType == DocumentType.NonGstRetailBill)
            ? (subtotal - totalItemDiscounts - billDiscount)
            : (totalTaxable + totalTax);

        var netPayableBeforeRound = netBeforeOtherAndRound + otherCharges;
        var grandTotal = Math.Round(netPayableBeforeRound, MidpointRounding.AwayFromZero);
        var roundOff = grandTotal - netPayableBeforeRound;

        return new BillingCalculationSummary
        {
            Lines = calculatedLines,
            SubTotal = subtotal,
            ItemDiscountTotal = totalItemDiscounts,
            BillDiscountPercentage = billDiscountPercentage,
            BillDiscountAmount = billDiscount,
            TotalDiscountAmount = totalItemDiscounts + billDiscount,
            TaxableAmount = totalTaxable,
            CgstAmount = totalCgst,
            SgstAmount = totalSgst,
            IgstAmount = totalIgst,
            TotalTaxAmount = totalTax,
            OtherCharges = otherCharges,
            RoundOffAmount = roundOff,
            GrandTotal = grandTotal
        };
    }
}
