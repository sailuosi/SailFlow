<template>
    <el-popover placement="top-end" :width="260" trigger="click" :teleported="true">
        <template #reference>
            <span
                class="el-button vcfieldset-trigger"
                style="margin-left: 15px; display: inline-flex; align-items: center;"
                title="列设置"
            >
                <svg
                    class="icon"
                    style="width: 1em; height: 1em; vertical-align: top; fill: currentColor; overflow: hidden;"
                    viewBox="0 0 1024 1024"
                    xmlns="http://www.w3.org/2000/svg"
                >
                    <path
                        d="M384 128h64v768h-64zM576 128h64v768h-64zM192 256h64v640H192zM768 256h64v640h-64zM64 384h64v512H64zM896 384h64v512h-64z"
                        fill="currentColor"
                    />
                </svg>
            </span>
        </template>
        <div class="vcfieldset-panel">
            <div class="vcfieldset-all">
                <el-checkbox
                    :model-value="selectAllChecked"
                    :indeterminate="selectAllIndeterminate"
                    :disabled="toggleableCount === 0"
                    @update:model-value="toggleSelectAll"
                >
                    全选
                </el-checkbox>
            </div>
            <el-divider class="vcfieldset-divider" />
            <VueDraggable
                v-model="dragList"
                :animation="150"
                handle=".vcfieldset-drag"
                filter=".vcfieldset-locked"
                :prevent-on-filter="false"
                class="vcfieldset-list"
            >
                <div
                    v-for="item in dragList"
                    :key="item.key"
                    class="vcfieldset-row"
                    :class="{ 'vcfieldset-locked': item.locked }"
                >
                    <span class="vcfieldset-drag" title="拖动调整顺序">⋮⋮</span>
                    <el-checkbox
                        class="vcfieldset-check"
                        :model-value="item.visible"
                        :disabled="item.locked"
                        @update:model-value="(v) => setVisible(item.key, v)"
                    >
                        {{ item.caption || item.key }}
                    </el-checkbox>
                </div>
            </VueDraggable>
        </div>
    </el-popover>
</template>

<script setup>
/**
 * vclist 翻页栏列设置：显隐 + 拖拽排序。
 * fields: [{ key, caption, locked?, visible? }]
 * 通过 update:order / update:visible 回写偏好。
 */
import { computed } from 'vue'
import { VueDraggable } from 'vue-draggable-plus'

defineOptions({ name: 'vcfieldset' })

const props = defineProps({
    fields: {
        type: Array,
        default: () => [],
    },
    order: {
        type: Array,
        default: () => [],
    },
    visible: {
        type: Object,
        default: () => ({}),
    },
})

const emit = defineEmits(['update:order', 'update:visible'])

const dragList = computed({
    get() {
        const map = new Map()
        ;(props.fields || []).forEach((f) => {
            if (f && f.key) map.set(f.key, f)
        })
        const keys =
            Array.isArray(props.order) && props.order.length
                ? props.order
                : (props.fields || []).map((f) => f.key)
        const list = []
        const seen = new Set()
        keys.forEach((k) => {
            if (!k || seen.has(k) || !map.has(k)) return
            const f = map.get(k)
            list.push({
                key: k,
                caption: f.caption || k,
                locked: !!f.locked,
                visible: f.locked ? true : props.visible[k] !== false,
            })
            seen.add(k)
        })
        ;(props.fields || []).forEach((f) => {
            if (!f?.key || seen.has(f.key)) return
            list.push({
                key: f.key,
                caption: f.caption || f.key,
                locked: !!f.locked,
                visible: f.locked ? true : props.visible[f.key] !== false,
            })
            seen.add(f.key)
        })
        return list
    },
    set(list) {
        if (!Array.isArray(list)) return
        const locked = []
        const rest = []
        list.forEach((i) => {
            if (!i?.key) return
            if (i.locked) locked.push(i.key)
            else rest.push(i.key)
        })
        // 锁定列始终置前，避免拖拽把操作列等挪走
        emit('update:order', locked.concat(rest))
    },
})

const toggleableCount = computed(() => dragList.value.filter((i) => !i.locked).length)

const selectAllChecked = computed(() => {
    const items = dragList.value.filter((i) => !i.locked)
    return items.length > 0 && items.every((i) => i.visible)
})

const selectAllIndeterminate = computed(() => {
    const items = dragList.value.filter((i) => !i.locked)
    const n = items.filter((i) => i.visible).length
    return n > 0 && n < items.length
})

function setVisible(key, val) {
    const next = { ...(props.visible || {}) }
    next[key] = !!val
    // 锁定列始终可见
    dragList.value.forEach((i) => {
        if (i.locked) next[i.key] = true
    })
    emit('update:visible', next)
}

function toggleSelectAll(checked) {
    const next = { ...(props.visible || {}) }
    dragList.value.forEach((i) => {
        if (i.locked) next[i.key] = true
        else next[i.key] = !!checked
    })
    emit('update:visible', next)
}
</script>

<style>
.vcfieldset-trigger {
    cursor: pointer;
}
.vcfieldset-panel {
    min-width: 200px;
}
.vcfieldset-all {
    padding: 0 4px;
}
.vcfieldset-divider {
    margin: 8px 0 !important;
}
.vcfieldset-list {
    max-height: 240px;
    overflow-y: auto;
}
.vcfieldset-row {
    display: flex;
    align-items: center;
    gap: 6px;
    height: 32px;
    padding: 0 4px;
    border-radius: 4px;
}
.vcfieldset-row:hover {
    background: var(--el-fill-color-light, #f5f7fa);
}
.vcfieldset-drag {
    cursor: move;
    color: #909399;
    user-select: none;
    flex: 0 0 auto;
    letter-spacing: -2px;
    font-size: 12px;
}
.vcfieldset-locked .vcfieldset-drag {
    cursor: not-allowed;
    opacity: 0.35;
}
.vcfieldset-check {
    flex: 1;
    min-width: 0;
}
</style>
