<template>
  <div class="biz-page" style="padding:24px">
    <el-alert
      title="erp_bill 详情页已移除。请从 Biz_Sa_Erp* 列表进入办理/详情。"
      type="info"
      show-icon
      :closable="false"
    />
    <el-button type="primary" style="margin-top:16px" @click="go">打开采购订单</el-button>
  </div>
</template>

<script setup lang="ts">
import { onMounted } from 'vue';
import { useRouter } from 'vue-router';
import { ERP_PO_LIST_PATH } from '@sail/api/erp';

defineOptions({ name: 'ErpBillDetailPage' });

const router = useRouter();
function go() {
  router.replace(ERP_PO_LIST_PATH);
}
onMounted(go);
</script>
