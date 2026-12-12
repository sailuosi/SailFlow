<template>
<formcard title="公海客户" width="" flex stretch>
  <template #toolbar><div ref="listHead"></div></template>
  <VC_List :api="api" :bus="bus" :page="pageData" :flex="true" height="100%" :position="listHead" :pageSize="30" :listFilters="{ InPool: '1' }" />
</formcard>
</template>
<script setup>
import { ref, onMounted } from 'vue'
import useDataBus from '@/uiext/gene/hook/pageDataBus.js'
import formcard from '@/ui/panels/formcard.vue'
import * as pageAPI from '../../account/Page/Biz_Sa_CrmAccountListapi.js'
import VC_List from '../../account/VC/ListVC/VC_Sa_CrmAccountList.vue'
const api = Object.assign({}, pageAPI)
const bus = useDataBus('Biz_Sa_CrmPoolList')
const pageData = ref({})
const listHead = ref(null)
onMounted(() => pageAPI.loadPageInit({}).then(res => { pageData.value = { ...(res||{}) } }))
</script>
