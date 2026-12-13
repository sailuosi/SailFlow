<template>
<formcard title="库存流水" flex stretch>
  <vclist :list="mlist" :total="total" :para="queryParams" @query="getlist" flex height="100%" query v-loading="loading">
    <vccol field="BillNo" caption="单据" width="140px" type="text"></vccol>
    <vccol field="BillType" caption="类型" width="100px" type="text"></vccol>
    <vccol field="BillOID" caption="单据OID" width="220px" type="text"></vccol>
    <vccol field="ProductName" caption="产品" width="160px" type="text"></vccol>
    <vccol field="WarehouseName" caption="仓库" width="120px" type="text"></vccol>
    <vccol field="Delta" caption="变动" width="90px" type="number"></vccol>
    <vccol field="AfterCount" caption="结存" width="90px" type="number"></vccol>
    <vccol field="Remark" caption="备注" width="140px" type="text"></vccol>
    <vccol field="SYS_Created" caption="时间" width="168px" type="datetime"></vccol>
  </vclist>
</formcard>
</template>
<script setup>
import { ref, onMounted } from 'vue'
import formcard from '@/ui/panels/formcard.vue'
import vclist from '@/ui/common/vclist/vclist.vue'
import vccol from '@/ui/common/vclist/vccol.vue'
import * as api from './Biz_Sa_ErpStockRecordListapi.js'
const mlist=ref([]); const total=ref(0); const loading=ref(false)
const queryParams=ref({ pageSize:30, pageNum:1 })
const getlist=()=>{ loading.value=true; api.queryBizSaErpStockRecordlist({ ...queryParams.value, page: queryParams.value.pageNum }).then(res=>{ mlist.value=res.Records||res.Items||res.records||[]; total.value=res.Total??0; loading.value=false }) }
onMounted(getlist)
</script>
