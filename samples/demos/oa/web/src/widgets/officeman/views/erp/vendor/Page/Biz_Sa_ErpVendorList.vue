<template>
<formcard title="供应商" width="" flex stretch>
    <template #toolbar>
        <div ref="listHead"></div>
    </template>
    <VC_List :api="api" :bus="bus" :page="pageData" :flex="true" height="100%" :position="listHead" :pageSize="30" />
</formcard>
</template>
<script setup>
import { ref, onMounted } from 'vue'
import useDataBus from "@/uiext/gene/hook/pageDataBus.js"
import formcard from "@/ui/panels/formcard.vue"
import * as pageAPI from "./Biz_Sa_ErpVendorListapi.js"
import VC_List from "../VC/ListVC/VC_Sa_ErpVendorList.vue"
const BizName = "Biz_Sa_ErpVendorList"
const api = Object.assign({}, pageAPI)
const bus = useDataBus(BizName)
const pageData = ref({})
const listHead = ref(null)
onMounted(() => {
  pageAPI.loadPageInit({}).then((res) => {
    pageData.value = { ...(res || {}), codeTable: res?.codeTable || res?.dicts || {} }
  })
})
</script>
