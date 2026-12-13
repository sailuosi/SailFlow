<template>
  <el-dialog
    v-model="opened"
    :title="''"
    :width="dialogWidth"
    :top="top"
    :fullscreen="false"
    :modal="modal"
    :append-to-body="appendToBody"
    :destroy-on-close="destroyOnClose"
    :close-on-click-modal="closeOnClickModal"
    :close-on-press-escape="closeOnPressEscape"
    :show-close="false"
    :draggable="false"
    :align-center="alignCenter"
    class="fm-dialog"
    :class="dialogClassList"
    :style="dialogInlineStyle"
    @opened="onOpened"
    @closed="onClosed"
    @close="onNativeClose"
  >
    <div ref="shellRef" class="fm-dialog__shell">
      <span
        v-for="edge in resizeEdges"
        :key="edge"
        class="fm-dialog__resize"
        :class="`fm-dialog__resize--${edge}`"
        @pointerdown.stop.prevent="onResizeStart($event, edge)"
      />

      <button
        v-if="showClose"
        type="button"
        class="fm-dialog__close"
        title="关闭"
        aria-label="关闭"
        @click.stop="close"
      >
        <svg viewBox="0 0 1024 1024" xmlns="http://www.w3.org/2000/svg" aria-hidden="true">
          <path
            fill="currentColor"
            d="M764.288 214.592 512 466.88 259.712 214.592a31.936 31.936 0 0 0-45.12 45.12L466.752 512 214.528 764.224a31.936 31.936 0 1 0 45.12 45.184L512 557.184l252.288 252.288a31.936 31.936 0 0 0 45.12-45.12L557.12 512.064l252.288-252.352a31.936 31.936 0 1 0-45.12-45.184z"
          />
        </svg>
      </button>

      <div class="fm-dialog__body">
        <slot v-if="!bodyNotLive || opened" :close="close" :title="title"></slot>
      </div>
    </div>
  </el-dialog>
</template>

<script setup lang="ts">
/**
 * 表单弹窗壳：无头、右上角关闭、四边可拖改尺寸；与 menupanel 搭配。
 *
 * 列表：
 * ```vue
 * <fmdialog v-model="visible" size="middle">
 *   <CustomerForm title="编辑客户">
 *     <template #footer="{ close }">
 *       <el-button @click="close">关闭</el-button>
 *     </template>
 *   </CustomerForm>
 * </fmdialog>
 * ```
 *
 * 标题写在 menupanel（或表单透传），不经 provide/inject。
 * 表单 `#footer` 先透传列表关闭再放确认；多区块配置 navGroups。
 */
import { computed, onBeforeUnmount, ref, watch } from 'vue'

defineOptions({ name: 'fmdialog' })

type FmDialogSize = 'big' | 'middle' | 'small'

const SIZE_PRESETS: Record<FmDialogSize, { width: string; height: string }> = {
  small: { width: '50vw', height: '60vh' },
  middle: { width: '70vw', height: '75vh' },
  big: { width: '90vw', height: '90vh' },
}

const resizeEdges = ['n', 's', 'e', 'w', 'ne', 'nw', 'se', 'sw'] as const
type ResizeEdge = (typeof resizeEdges)[number]

const props = withDefaults(
  defineProps<{
    title?: string
    /** big / middle / small，默认 middle */
    size?: FmDialogSize
    /** 覆盖 size 宽度 */
    width?: string
    /** 覆盖 size 高度 */
    height?: string
    top?: string
    alignCenter?: boolean
    modal?: boolean
    appendToBody?: boolean
    destroyOnClose?: boolean
    closeOnClickModal?: boolean
    closeOnPressEscape?: boolean
    showClose?: boolean
    bodyNotLive?: boolean
    customClass?: string | string[] | Record<string, boolean>
    minWidth?: number
    minHeight?: number
  }>(),
  {
    title: '',
    size: 'middle',
    width: '',
    height: '',
    top: '4vh',
    alignCenter: true,
    modal: true,
    appendToBody: true,
    destroyOnClose: false,
    closeOnClickModal: false,
    closeOnPressEscape: true,
    showClose: true,
    bodyNotLive: false,
    customClass: '',
    minWidth: 360,
    minHeight: 320,
  },
)

const emit = defineEmits<{
  (e: 'close'): void
  (e: 'closed'): void
  (e: 'opened'): void
}>()

const opened = defineModel<boolean>({ type: Boolean, default: false })

const shellRef = ref<HTMLElement | null>(null)
/** 拖拽后覆盖的像素宽高；打开或 size/显式宽高变化时重置 */
const overrideSize = ref<{ width: number; height: number } | null>(null)

const preset = computed(() => SIZE_PRESETS[props.size] || SIZE_PRESETS.middle)

const dialogWidth = computed(() => {
  if (overrideSize.value) return `${overrideSize.value.width}px`
  if (props.width) return props.width
  return preset.value.width
})

const resolvedHeight = computed(() => {
  if (overrideSize.value) return `${overrideSize.value.height}px`
  if (props.height) return props.height
  return preset.value.height
})

const dialogInlineStyle = computed(() => ({
  height: resolvedHeight.value,
  maxHeight: 'calc(100vh - 24px)',
  marginTop: props.alignCenter ? undefined : props.top,
}))

const dialogClassList = computed(() => {
  const list = [`fm-dialog--${props.size}`]
  if (props.customClass) {
    if (typeof props.customClass === 'string') list.push(props.customClass)
    else if (Array.isArray(props.customClass)) list.push(...props.customClass.filter(Boolean))
  }
  return list
})

function close() {
  if (!opened.value) return
  opened.value = false
}

watch(
  () => [props.size, props.width, props.height, opened.value] as const,
  () => {
    if (opened.value) overrideSize.value = null
  },
)

function onOpened() {
  overrideSize.value = null
  emit('opened')
}

function onNativeClose() {
  emit('close')
}

function onClosed() {
  overrideSize.value = null
  emit('closed')
}

/* ---------- resize ---------- */
let resizing = false
let resizeEdge: ResizeEdge | null = null
let startX = 0
let startY = 0
let startW = 0
let startH = 0
let dialogEl: HTMLElement | null = null
let prevUserSelect = ''

function findDialogEl(): HTMLElement | null {
  const shell = shellRef.value
  if (!shell) return null
  return shell.closest('.el-dialog.fm-dialog') as HTMLElement | null
}

function onResizeStart(e: PointerEvent, edge: ResizeEdge) {
  dialogEl = findDialogEl()
  if (!dialogEl) return

  const rect = dialogEl.getBoundingClientRect()
  resizing = true
  resizeEdge = edge
  startX = e.clientX
  startY = e.clientY
  startW = rect.width
  startH = rect.height

  overrideSize.value = { width: Math.round(startW), height: Math.round(startH) }

  prevUserSelect = document.body.style.userSelect
  document.body.style.userSelect = 'none'
  document.documentElement.classList.add('fm-dialog-resizing')

  window.addEventListener('pointermove', onResizeMove)
  window.addEventListener('pointerup', onResizeEnd)
  window.addEventListener('pointercancel', onResizeEnd)
}

function onResizeMove(e: PointerEvent) {
  if (!resizing || !resizeEdge) return

  const dx = e.clientX - startX
  const dy = e.clientY - startY
  const maxW = window.innerWidth - 24
  const maxH = window.innerHeight - 24

  let nextW = startW
  let nextH = startH

  if (resizeEdge.includes('e')) nextW = startW + dx
  if (resizeEdge.includes('w')) nextW = startW - dx
  if (resizeEdge.includes('s')) nextH = startH + dy
  if (resizeEdge.includes('n')) nextH = startH - dy

  nextW = Math.min(maxW, Math.max(props.minWidth, nextW))
  nextH = Math.min(maxH, Math.max(props.minHeight, nextH))

  overrideSize.value = { width: Math.round(nextW), height: Math.round(nextH) }
}

function onResizeEnd() {
  resizing = false
  resizeEdge = null
  document.body.style.userSelect = prevUserSelect
  document.documentElement.classList.remove('fm-dialog-resizing')
  dialogEl = null
  window.removeEventListener('pointermove', onResizeMove)
  window.removeEventListener('pointerup', onResizeEnd)
  window.removeEventListener('pointercancel', onResizeEnd)
}

onBeforeUnmount(() => {
  onResizeEnd()
})

defineExpose({ close, opened })
</script>

<style lang="scss">
.el-dialog.fm-dialog {
  padding: 0;
  overflow: hidden;
  display: flex;
  flex-direction: column;
  border-radius: 12px;
  border: 1px solid var(--el-border-color-lighter, #ebeef5);
  box-shadow: 0 16px 48px rgba(15, 23, 42, 0.18);
  background: var(--el-bg-color, #fff);
}

html.dark .el-dialog.fm-dialog {
  border-color: rgba(255, 255, 255, 0.12);
  box-shadow: 0 16px 48px rgba(0, 0, 0, 0.45);
  background: var(--el-bg-color, #1c1c1c);
}

.el-dialog.fm-dialog > .el-dialog__header {
  display: none;
  height: 0;
  padding: 0;
  margin: 0;
  border: none;
}

.el-dialog.fm-dialog > .el-dialog__body {
  position: relative;
  flex: 1 1 auto;
  min-height: 0;
  padding: 0;
  margin: 0;
  overflow: hidden;
  display: flex;
  flex-direction: column;
  border-radius: 12px;
  height: 100%;
}

.el-dialog.fm-dialog .fm-dialog__shell {
  position: relative;
  flex: 1 1 auto;
  min-height: 0;
  height: 100%;
  display: flex;
  flex-direction: column;
}

.el-dialog.fm-dialog .fm-dialog__body {
  flex: 1 1 auto;
  min-height: 0;
  width: 100%;
  height: 100%;
  box-sizing: border-box;
  overflow: hidden;
  display: flex;
  flex-direction: column;
  border-radius: 12px;
}

.el-dialog.fm-dialog .fm-dialog__body > * {
  flex: 1 1 auto;
  min-height: 0;
  height: 100%;
}

.el-dialog.fm-dialog .fm-dialog__close {
  position: absolute;
  top: 10px;
  right: 10px;
  z-index: 30;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  width: 32px;
  height: 32px;
  margin: 0;
  padding: 0;
  border: 1px solid var(--el-border-color-lighter, #ebeef5);
  border-radius: 8px;
  background: color-mix(in srgb, var(--el-bg-color, #fff) 86%, var(--el-fill-color, #f0f2f5));
  color: var(--el-text-color-regular, #606266);
  cursor: pointer;
  box-shadow: 0 2px 8px rgba(15, 23, 42, 0.08);
  transition: background-color 0.15s ease, color 0.15s ease, border-color 0.15s ease;
}

.el-dialog.fm-dialog .fm-dialog__close:hover {
  color: #fff;
  border-color: transparent;
  background: rgba(239, 68, 68, 0.92);
}

html.dark .el-dialog.fm-dialog .fm-dialog__close {
  border-color: rgba(255, 255, 255, 0.14);
  background: rgba(40, 40, 48, 0.92);
  color: #e5eaf3;
  box-shadow: 0 2px 8px rgba(0, 0, 0, 0.35);
}

html.dark .el-dialog.fm-dialog .fm-dialog__close:hover {
  background: rgba(239, 68, 68, 0.92);
  color: #fff;
}

.el-dialog.fm-dialog .fm-dialog__close svg {
  width: 14px;
  height: 14px;
  display: block;
}

.el-dialog.fm-dialog .fm-dialog__resize {
  position: absolute;
  z-index: 25;
  background: transparent;
}

.el-dialog.fm-dialog .fm-dialog__resize--n,
.el-dialog.fm-dialog .fm-dialog__resize--s {
  left: 8px;
  right: 8px;
  height: 6px;
  cursor: ns-resize;
}
.el-dialog.fm-dialog .fm-dialog__resize--n {
  top: 0;
}
.el-dialog.fm-dialog .fm-dialog__resize--s {
  bottom: 0;
}

.el-dialog.fm-dialog .fm-dialog__resize--e,
.el-dialog.fm-dialog .fm-dialog__resize--w {
  top: 8px;
  bottom: 8px;
  width: 6px;
  cursor: ew-resize;
}
.el-dialog.fm-dialog .fm-dialog__resize--e {
  right: 0;
}
.el-dialog.fm-dialog .fm-dialog__resize--w {
  left: 0;
}

.el-dialog.fm-dialog .fm-dialog__resize--ne,
.el-dialog.fm-dialog .fm-dialog__resize--nw,
.el-dialog.fm-dialog .fm-dialog__resize--se,
.el-dialog.fm-dialog .fm-dialog__resize--sw {
  width: 10px;
  height: 10px;
}
.el-dialog.fm-dialog .fm-dialog__resize--ne {
  top: 0;
  right: 0;
  cursor: nesw-resize;
}
.el-dialog.fm-dialog .fm-dialog__resize--nw {
  top: 0;
  left: 0;
  cursor: nwse-resize;
}
.el-dialog.fm-dialog .fm-dialog__resize--se {
  bottom: 0;
  right: 0;
  cursor: nwse-resize;
}
.el-dialog.fm-dialog .fm-dialog__resize--sw {
  bottom: 0;
  left: 0;
  cursor: nesw-resize;
}

html.fm-dialog-resizing iframe,
html.fm-dialog-resizing .el-table {
  pointer-events: none;
}
</style>
