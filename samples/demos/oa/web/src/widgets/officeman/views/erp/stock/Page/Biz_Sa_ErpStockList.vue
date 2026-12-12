<template>
<formcard title="库存结存" flex stretch>
  <vclist :list="mlist" :total="total" :para="queryParams" @query="getlist" flex height="100%" query v-loading="loading">
    <vccol field="ProductCode" caption="产品编码" width="120px" type="text"></vccol>
    <vccol field="ProductName" caption="产品" width="180px" type="text"></vccol>
    <vccol field="WarehouseName" caption="仓库" width="140px" type="text"></vccol>
    <vccol field="Count" caption="数量" width="100px" type="number"></vccol>
  </vclist>
</formcard>
</template>
<script setup>
import { ref, onMounted } from 'vue'
import formcard from '@/ui/panels/formcard.vue'
import vclist from '@/ui/common/vclist/vclist.vue'
import vccol from '@/ui/common/vclist/vccol.vue'
import * as api from './Biz_Sa_ErpStockListapi.js'
const mlist=ref([]); const total=ref(0); const loading=ref(false)
const queryParams=ref({ pageSize:30, pageNum:1 })
const getlist=()=>{ loading.value=true; api.queryBizSaErpStocklist({ ...queryParams.value, page: queryParams.value.pageNum }).then(res=>{ mlist.value=res.Records||res.Items||res.records||[]; total.value=res.Total??0; loading.value=false }) }
onMounted(getlist)
</script>
