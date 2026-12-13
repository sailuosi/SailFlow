namespace SleveenAdmin.Business.Erp.Service;

/// <summary>单据行税额与头汇总：行 total=price*count，tax=total*taxPercent；头 Amount = 货价+税额-折扣。</summary>
public static class ErpBillCalc
{
    public static void ApplyLine(decimal? count, decimal? price, decimal? taxPercent,
        out decimal amount, out decimal taxPrice)
    {
        var c = count ?? 0m;
        var p = price ?? 0m;
        amount = Math.Round(c * p, 2);
        var tp = taxPercent ?? 0m;
        taxPrice = Math.Round(amount * tp / 100m, 2);
    }

    public static void SummarizeHeader(
        IEnumerable<(decimal amount, decimal taxPrice, decimal count)> lines,
        decimal? discountPercent,
        decimal? discountPrice,
        out decimal totalCount,
        out decimal totalProductPrice,
        out decimal totalTaxPrice,
        out decimal discPrice,
        out decimal amount)
    {
        totalCount = 0m;
        totalProductPrice = 0m;
        totalTaxPrice = 0m;
        foreach (var ln in lines)
        {
            totalCount += ln.count;
            totalProductPrice += ln.amount;
            totalTaxPrice += ln.taxPrice;
        }
        discPrice = discountPrice ?? 0m;
        if (discPrice <= 0 && (discountPercent ?? 0) > 0)
            discPrice = Math.Round(totalProductPrice * discountPercent!.Value / 100m, 2);
        amount = Math.Round(totalProductPrice + totalTaxPrice - discPrice, 2);
    }
}
