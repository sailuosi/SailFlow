using mooSQL.data;

namespace SleveenAdmin.Sailflow.Biz.Erp;

/// <summary>OnFinish(Approved) 同事务过账：库存 ±、流水、订单数量/收付款回写；幂等看 Posted。</summary>
public sealed class ErpStockPosting(ErpDocStore docs)
{
    public void PostIfNeeded(ErpDocCatalog.DocMeta meta, string bizPk, SQLBuilder kit)
    {
        if (meta.Posting == ErpDocCatalog.PostingKind.None) return;
        var sql = ErpDocStore.BizSql();
        var header = docs.GetHeader(meta, bizPk)
            ?? throw new InvalidOperationException("bill not found for posting");
        if (ErpDocStore.AsInt(header.GetValueOrDefault("Posted")) == 1) return;

        var headerId = ErpDocStore.AsGuid(header[meta.HeaderOid]) ?? Guid.Empty;
        var lines = docs.GetLines(meta, headerId);
        var whId = ErpDocStore.AsGuid(header.GetValueOrDefault("WarehouseOID"));
        var whName = ErpDocStore.AsStr(header.GetValueOrDefault("WarehouseName"));
        var billNo = ErpDocStore.AsStr(header.GetValueOrDefault("BillNo"));

        switch (meta.Posting)
        {
            case ErpDocCatalog.PostingKind.Pin:
            case ErpDocCatalog.PostingKind.Xin:
            case ErpDocCatalog.PostingKind.Sr:
                foreach (var ln in lines)
                    AdjustStock(sql, ln, whId, whName, +ErpDocStore.AsDec(ln.GetValueOrDefault("Count")), headerId, billNo, meta.FormCode);
                if (meta.Posting == ErpDocCatalog.PostingKind.Pin)
                    WriteBackOrderQty(sql, lines, "Sa_ErpPoLine", "Sa_ErpPoLineOID", "InCount");
                if (meta.Posting == ErpDocCatalog.PostingKind.Sr)
                    WriteBackOrderQty(sql, lines, "Sa_ErpSoLine", "Sa_ErpSoLineOID", "ReturnCount");
                break;
            case ErpDocCatalog.PostingKind.Pr:
            case ErpDocCatalog.PostingKind.Xout:
            case ErpDocCatalog.PostingKind.Sout:
                foreach (var ln in lines)
                    AdjustStock(sql, ln, whId, whName, -ErpDocStore.AsDec(ln.GetValueOrDefault("Count")), headerId, billNo, meta.FormCode);
                if (meta.Posting == ErpDocCatalog.PostingKind.Pr)
                    WriteBackOrderQty(sql, lines, "Sa_ErpPoLine", "Sa_ErpPoLineOID", "ReturnCount");
                if (meta.Posting == ErpDocCatalog.PostingKind.Sout)
                    WriteBackOrderQty(sql, lines, "Sa_ErpSoLine", "Sa_ErpSoLineOID", "OutCount");
                break;
            case ErpDocCatalog.PostingKind.Move:
                var toWh = ErpDocStore.AsGuid(header.GetValueOrDefault("ToWarehouseOID"));
                var toName = ErpDocStore.AsStr(header.GetValueOrDefault("ToWarehouseName"));
                if (toWh == null) throw new InvalidOperationException("ToWarehouseOID required");
                foreach (var ln in lines)
                {
                    var qty = ErpDocStore.AsDec(ln.GetValueOrDefault("Count"));
                    AdjustStock(sql, ln, whId, whName, -qty, headerId, billNo, meta.FormCode);
                    AdjustStock(sql, ln, toWh, toName, +qty, headerId, billNo, meta.FormCode);
                }
                break;
            case ErpDocCatalog.PostingKind.Check:
                foreach (var ln in lines)
                {
                    var target = ErpDocStore.AsDec(ln.GetValueOrDefault("Count"));
                    if (target < 0) throw new InvalidOperationException("盘点数量不能为负");
                    var cur = GetStockCount(sql, ErpDocStore.AsGuid(ln.GetValueOrDefault("ProductOID")), whId);
                    AdjustStock(sql, ln, whId, whName, target - cur, headerId, billNo, meta.FormCode);
                }
                break;
            case ErpDocCatalog.PostingKind.Pay:
                WriteBackMoney(sql, lines, "Sa_ErpPin", "Sa_ErpPinOID", "PaidAmount");
                break;
            case ErpDocCatalog.PostingKind.Collect:
                WriteBackMoney(sql, lines, "Sa_ErpSout", "Sa_ErpSoutOID", "CollectedAmount");
                break;
        }

        docs.MarkPosted(meta, headerId);
    }

    static void WriteBackOrderQty(SQLBuilder kit, List<Dictionary<string, object?>> lines, string lineTable, string lineOid, string field)
    {
        foreach (var ln in lines)
        {
            var src = ErpDocStore.AsGuid(ln.GetValueOrDefault("OrderLineOID"))
                      ?? ErpDocStore.AsGuid(ln.GetValueOrDefault("SourceLineOID"));
            if (src == null) continue;
            var qty = ErpDocStore.AsDec(ln.GetValueOrDefault("Count"));
            var dt = kit.clear().select($"mtb.{field} as v").from($"{lineTable} as mtb").where($"mtb.{lineOid}", src.Value).query();
            var cur = dt.Rows.Count == 0 ? 0m : ErpDocStore.AsDec(dt.Rows[0]["v"]);
            kit.clear().setTable(lineTable).set(field, cur + qty).where(lineOid, src.Value).doUpdate();
        }
    }

    static void WriteBackMoney(SQLBuilder kit, List<Dictionary<string, object?>> lines, string headerTable, string headerOid, string paidField)
    {
        foreach (var ln in lines)
        {
            var src = ErpDocStore.AsGuid(ln.GetValueOrDefault("SourceBillOID"))
                      ?? ErpDocStore.AsGuid(ln.GetValueOrDefault("SourceLineOID"));
            if (src == null) throw new InvalidOperationException("SourceBillOID required");
            var pay = ErpDocStore.AsDec(ln.GetValueOrDefault("Amount"));
            var dt = kit.clear().select($"mtb.Amount, mtb.{paidField} as Paid")
                .from($"{headerTable} as mtb").where($"mtb.{headerOid}", src.Value).query();
            if (dt.Rows.Count == 0) throw new InvalidOperationException("source bill not found");
            var amount = ErpDocStore.AsDec(dt.Rows[0]["Amount"]);
            var paid = ErpDocStore.AsDec(dt.Rows[0]["Paid"]);
            if (paid + pay > amount + 0.0001m)
                throw new InvalidOperationException("收付款金额超额");
            kit.clear().setTable(headerTable).set(paidField, paid + pay).where(headerOid, src.Value).doUpdate();
        }
    }

    static decimal GetStockCount(SQLBuilder kit, Guid? productId, Guid? whId)
    {
        if (productId == null || whId == null) return 0;
        var dt = kit.clear().select("mtb.Count").from("Sa_ErpStock as mtb")
            .where("mtb.ProductOID", productId.Value)
            .where("mtb.WarehouseOID", whId.Value)
            .whereIsOrNull("mtb.SYS_Deleted", 0)
            .query();
        return dt.Rows.Count == 0 ? 0 : ErpDocStore.AsDec(dt.Rows[0]["Count"]);
    }

    static void AdjustStock(SQLBuilder kit, Dictionary<string, object?> ln, Guid? whId, string whName, decimal delta,
        Guid billId, string billNo, string billType)
    {
        if (delta == 0) return;
        var productId = ErpDocStore.AsGuid(ln.GetValueOrDefault("ProductOID"))
            ?? throw new InvalidOperationException("line ProductOID required");
        if (whId == null) throw new InvalidOperationException("WarehouseOID required");

        var productCode = ErpDocStore.AsStr(ln.GetValueOrDefault("ProductCode"));
        var productName = ErpDocStore.AsStr(ln.GetValueOrDefault("ProductName"));
        var warehouseId = whId.Value;
        var dt = kit.clear().select("mtb.*").from("Sa_ErpStock as mtb")
            .where("mtb.ProductOID", productId)
            .where("mtb.WarehouseOID", warehouseId)
            .whereIsOrNull("mtb.SYS_Deleted", 0)
            .query();

        decimal after;
        var now = DateTime.Now;
        if (dt.Rows.Count == 0)
        {
            if (delta < 0) throw new InvalidOperationException("库存不足");
            after = delta;
            kit.clear()
                .set("Sa_ErpStockOID", Guid.NewGuid())
                .set("ProductOID", productId)
                .set("ProductCode", productCode)
                .set("ProductName", productName)
                .set("WarehouseOID", warehouseId)
                .set("WarehouseName", whName)
                .set("Count", after)
                .set("SYS_Created", now)
                .set("SYS_LAST_UPD", now)
                .set("SYS_Deleted", 0)
                .setTable("Sa_ErpStock")
                .doInsert();
        }
        else
        {
            var cur = ErpDocStore.AsDec(dt.Rows[0]["Count"]);
            after = cur + delta;
            if (after < 0) throw new InvalidOperationException("库存不足");
            var stockOid = ErpDocStore.AsGuid(dt.Rows[0]["Sa_ErpStockOID"])!.Value;
            kit.clear().setTable("Sa_ErpStock").set("Count", after).set("SYS_LAST_UPD", now)
                .where("Sa_ErpStockOID", stockOid).doUpdate();
        }

        kit.clear()
            .set("Sa_ErpStockRecordOID", Guid.NewGuid())
            .set("ProductOID", productId)
            .set("ProductName", productName)
            .set("WarehouseOID", warehouseId)
            .set("WarehouseName", whName)
            .set("Delta", delta)
            .set("AfterCount", after)
            .set("BillOID", billId)
            .set("BillNo", billNo)
            .set("BillType", billType)
            .set("SYS_Created", now)
            .set("SYS_LAST_UPD", now)
            .set("SYS_Deleted", 0)
            .setTable("Sa_ErpStockRecord")
            .doInsert();
    }
}
