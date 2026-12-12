<script setup lang="ts">
import { listLeads, saveLead } from '../../api/crm';
import CrmSimpleListPage from './CrmSimpleListPage.vue';
</script>

<template>
  <CrmSimpleListPage
    title="线索"
    :load="async () => listLeads()"
    :save="async (b) => saveLead(b)"
    name-key="leadName"
    :fields="[
      { key: 'leadName', label: '线索名称' },
      { key: 'mobile', label: '手机' },
      { key: 'source', label: '来源' },
    ]"
  />
</template>
