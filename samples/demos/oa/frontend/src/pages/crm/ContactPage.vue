<script setup lang="ts">
import { listContacts, saveContact } from '../../api/crm';
import CrmSimpleListPage from './CrmSimpleListPage.vue';
</script>

<template>
  <CrmSimpleListPage
    title="联系人"
    :load="async () => listContacts()"
    :save="async (b) => saveContact(b)"
    name-key="contactName"
    :fields="[
      { key: 'contactName', label: '姓名' },
      { key: 'mobile', label: '手机' },
      { key: 'title', label: '职位' },
    ]"
  />
</template>
