<script setup lang="ts">
import { listAccounts, saveAccount } from '../../api/crm';
import CrmSimpleListPage from './CrmSimpleListPage.vue';
</script>

<template>
  <CrmSimpleListPage
    title="客户"
    :load="async () => listAccounts()"
    :save="async (b) => saveAccount(b)"
    name-key="accountName"
    :fields="[
      { key: 'accountName', label: '客户名称' },
      { key: 'industry', label: '行业' },
    ]"
  />
</template>
