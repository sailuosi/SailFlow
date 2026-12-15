<template>
  <div class="biz-page" style="padding:24px">
    <el-alert
      title="统一 erp_bill 薄栈已移除。请使用 Biz_Sa_Erp* 分表列表（如采购订单）。"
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

defineOptions({ name: 'ErpBillPage' });

const router = useRouter();
function go() {
  router.replace(ERP_PO_LIST_PATH);
}
onMounted(go);
</script>
