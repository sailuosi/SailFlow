<script setup lang="ts">
import { listOpps, saveOpp } from '../../api/crm';
import CrmSimpleListPage from './CrmSimpleListPage.vue';
</script>

<template>
  <CrmSimpleListPage
    title="商机"
    :load="async () => listOpps()"
    :save="async (b) => saveOpp(b)"
    name-key="oppName"
    :fields="[
      { key: 'oppName', label: '商机名称' },
      { key: 'accountName', label: '客户' },
      { key: 'amount', label: '金额', type: 'number' },
      { key: 'stageName', label: '阶段' },
    ]"
  />
</template>
