<template>
  <div ref="rootEl" class="sf-diagram-viewer" v-loading="isLoading">
    <div ref="canvasEl" class="sf-diagram-viewer__canvas" />
    <el-empty
      v-if="loadError"
      class="sf-diagram-viewer__empty"
      :description="loadError"
      :image-size="72"
    />
    <div v-if="viewer && !isLoading && !loadError" class="sf-diagram-viewer__zoom sf-no-print">
      <el-button-group size="small">
        <el-button :disabled="zoom <= 0.3" @click="zoomOut">缩小</el-button>
        <el-button style="width: 72px" disabled>{{ Math.round(zoom * 100) }}%</el-button>
        <el-button :disabled="zoom >= 3.9" @click="zoomIn">放大</el-button>
        <el-button @click="fitViewport">适应</el-button>
      </el-button-group>
      <div class="sf-diagram-viewer__legend">
        <span class="sf-diagram-viewer__dot sf-diagram-viewer__dot--primary" />当前
        <span class="sf-diagram-viewer__dot sf-diagram-viewer__dot--success" />已办
        <span class="sf-diagram-viewer__dot sf-diagram-viewer__dot--danger" />退回/撤销
      </div>
    </div>

    <div
      v-show="trackOpen"
      ref="trackEl"
      class="sf-diagram-viewer__track sf-no-print"
      role="tooltip"
      :style="trackStyle"
      @mouseenter="cancelHideTrack"
      @mouseleave="scheduleHideTrack"
    >
      <div class="sf-diagram-viewer__track-arrow" aria-hidden="true" />
      <div class="sf-diagram-viewer__track-hd">
        <div>
          <div class="sf-diagram-viewer__track-name">{{ trackTitle }}</div>
          <div class="sf-diagram-viewer__track-sub">
            {{
              trackItems.length
                ? `本节点办理轨迹 · ${trackItems.length} 条`
                : '本节点办理轨迹'
            }}
          </div>
        </div>
        <span
          v-if="trackBadge"
          class="sf-diagram-viewer__track-tag"
          :class="`sf-diagram-viewer__track-tag--${trackBadge.tone}`"
        >
          {{ trackBadge.label }}
        </span>
      </div>
      <ol v-if="trackItems.length" class="sf-diagram-viewer__tl">
        <li v-for="item in trackItems" :key="item.key" class="sf-diagram-viewer__tl-item">
          <span
            class="sf-diagram-viewer__tl-dot"
            :class="`sf-diagram-viewer__tl-dot--${item.tone}`"
            aria-hidden="true"
          />
          <div class="sf-diagram-viewer__tl-body">
            <div class="sf-diagram-viewer__tl-row">
              <strong>{{ item.stateLabel }}</strong>
              <time v-if="item.createdText">{{ item.createdText }}</time>
            </div>
            <div v-if="item.meta" class="sf-diagram-viewer__tl-meta">{{ item.meta }}</div>
            <p v-if="item.comment" class="sf-diagram-viewer__tl-comment">{{ item.comment }}</p>
          </div>
        </li>
      </ol>
      <div v-else class="sf-diagram-viewer__track-empty">暂无本节点办理轨迹</div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed, onBeforeUnmount, onMounted, ref, shallowRef, watch } from 'vue';
import BpmnViewer from 'bpmn-js/lib/Viewer';
import type Canvas from 'diagram-js/lib/core/Canvas';
import type ElementRegistry from 'diagram-js/lib/core/ElementRegistry';
import type EventBus from 'diagram-js/lib/core/EventBus';
import MoveCanvasModule from 'diagram-js/lib/navigation/movecanvas';
import 'bpmn-js/dist/assets/diagram-js.css';
import 'bpmn-js/dist/assets/bpmn-js.css';
import 'bpmn-js/dist/assets/bpmn-font/css/bpmn-embedded.css';
import { pickField } from '@sail/utils/sailResult';
import { formatTime } from '@sail/utils/formatTime';

defineOptions({ name: 'SailProcessDiagramViewer' });

type ActivityOpinion = { comment?: string; signPicUrl?: string };
type TrackTone = 'ok' | 'warn' | 'now' | 'info';

type TrackItem = {
  key: string;
  stateLabel: string;
  createdText: string;
  meta: string;
  comment: string;
  tone: TrackTone;
};

type BpmnLike = {
  id?: string;
  type?: string;
  waypoints?: unknown;
  labelTarget?: BpmnLike;
  businessObject?: { name?: string; $type?: string };
};

const ACTIVITY_STATE: Record<number, string> = {
  1: '待办',
  2: '办理中',
  4: '已完成',
  5: '已挂起',
  6: '已撤销',
  7: '已退回'
};

const HOVERABLE_TYPE = /Task|SubProcess|CallActivity|Transaction/;

const props = defineProps<{
  xml?: string | null;
  /** 工作台 ActivityInstances；按 ActivityState 着色 */
  activityInstances?: Record<string, unknown>[] | null;
  /** 当前任务节点 ActivityId，优先标为当前 */
  currentActivityId?: string | null;
  /** key=ActivityInstanceId → 意见 */
  activityOpinions?: Record<string, ActivityOpinion> | null;
}>();

const rootEl = ref<HTMLDivElement>();
const canvasEl = ref<HTMLDivElement>();
const trackEl = ref<HTMLDivElement>();
const viewer = shallowRef<InstanceType<typeof BpmnViewer> | null>(null);
const isLoading = ref(false);
const loadError = ref('');
const zoom = ref(1);
const trackOpen = ref(false);
const trackActivityId = ref('');
const trackTitle = ref('');
const trackLeft = ref(0);
const trackTop = ref(0);

let importRevision = 0;
let resizeObserver: ResizeObserver | undefined;
let needsFit = false;
let hideTimer: ReturnType<typeof setTimeout> | undefined;
let boundEventBus: EventBus | null = null;

const trackStyle = computed(() => ({
  left: `${trackLeft.value}px`,
  top: `${trackTop.value}px`
}));

const trackItems = computed(() => {
  const activityId = trackActivityId.value;
  if (!activityId) return [] as TrackItem[];
  const rows = (props.activityInstances || [])
    .filter((a) => String(pickField(a, 'ActivityId', 'activityId') || '') === activityId)
    .slice()
    .sort((a, b) => {
      const ta = Date.parse(String(pickField(a, 'CreatedDateTime', 'createdDateTime') || '')) || 0;
      const tb = Date.parse(String(pickField(b, 'CreatedDateTime', 'createdDateTime') || '')) || 0;
      return ta - tb;
    });

  return rows.map((a, idx) => {
    const id = String(
      pickField(a, 'ActivityInstanceId', 'activityInstanceId', 'Id', 'id') || `${activityId}-${idx}`
    );
    const st = Number(pickField(a, 'ActivityState', 'activityState') || 0);
    const signNames = String(pickField(a, 'SignNames', 'signNames') || '').trim();
    const endedName = String(pickField(a, 'EndedUserName', 'endedUserName') || '').trim();
    const endedRaw = pickField(a, 'EndedDateTime', 'endedDateTime');
    const createdRaw = pickField(a, 'CreatedDateTime', 'createdDateTime');
    const parts: string[] = [];
    if (signNames) parts.push(`办理人 ${signNames}`);
    if (endedName) parts.push(`完成人 ${endedName}`);
    if (endedRaw) parts.push(formatTime(endedRaw));
    const opinion = props.activityOpinions?.[id];
    return {
      key: id,
      stateLabel: ACTIVITY_STATE[st] || `状态 ${st}`,
      createdText: createdRaw ? formatTime(createdRaw) : '',
      meta: parts.join(' · '),
      comment: String(opinion?.comment || '').trim(),
      tone: toneOfState(st)
    } satisfies TrackItem;
  });
});

const trackBadge = computed(() => {
  const activityId = trackActivityId.value;
  if (!activityId) return null;
  const current = String(props.currentActivityId || '').trim();
  if (current && current === activityId) return { label: '当前', tone: 'now' as const };

  let hasNow = false;
  let hasWarn = false;
  let hasOk = false;
  for (const a of props.activityInstances || []) {
    if (String(pickField(a, 'ActivityId', 'activityId') || '') !== activityId) continue;
    const st = Number(pickField(a, 'ActivityState', 'activityState') || 0);
    if (st === 1 || st === 2) hasNow = true;
    else if (st === 6 || st === 7) hasWarn = true;
    else if (st === 4) hasOk = true;
  }
  if (hasNow) return { label: '当前', tone: 'now' as const };
  if (hasWarn) return { label: '退回/撤销', tone: 'warn' as const };
  if (hasOk) return { label: '已办', tone: 'ok' as const };
  return null;
});

function toneOfState(st: number): TrackTone {
  if (st === 1 || st === 2) return 'now';
  if (st === 4) return 'ok';
  if (st === 6 || st === 7) return 'warn';
  return 'info';
}

function destroyViewer() {
  unbindHover();
  hideTrackImmediate();
  viewer.value?.destroy();
  viewer.value = null;
}

function fitViewport() {
  const container = canvasEl.value;
  if (!viewer.value || isLoading.value || !container?.clientWidth || !container.clientHeight) return;
  const canvas = viewer.value.get<Canvas>('canvas');
  canvas.resized();
  zoom.value = canvas.zoom('fit-viewport', {
    x: container.clientWidth / 2,
    y: container.clientHeight / 2
  });
  needsFit = false;
}

function zoomIn(step = 0.1) {
  const canvas = viewer.value?.get<Canvas>('canvas');
  if (canvas) zoom.value = canvas.zoom(Math.min(4, zoom.value + step));
}

function zoomOut(step = 0.1) {
  const canvas = viewer.value?.get<Canvas>('canvas');
  if (canvas && zoom.value > 0.2) zoom.value = canvas.zoom(Math.max(0.2, zoom.value - step));
}

function clearMarkers() {
  if (!viewer.value) return;
  const canvas = viewer.value.get<Canvas>('canvas');
  const registry = viewer.value.get<ElementRegistry>('elementRegistry');
  for (const el of registry.getAll()) {
    if (!('id' in el) || !el.id) continue;
    canvas.removeMarker(el.id, 'sf-highlight-primary');
    canvas.removeMarker(el.id, 'sf-highlight-success');
    canvas.removeMarker(el.id, 'sf-highlight-danger');
  }
}

/**
 * ActivityState：1 待办 / 2 办理中 → 当前；4 已完成 → 已办；6 撤销 / 7 退回 → 警示。
 * 同一 ActivityId 多实例时：当前优先于已办，警示优先于已办。
 */
function applyHighlights() {
  if (!viewer.value || isLoading.value) return;
  clearMarkers();
  const canvas = viewer.value.get<Canvas>('canvas');
  const registry = viewer.value.get<ElementRegistry>('elementRegistry');

  type Rank = 'success' | 'primary' | 'danger';
  const rankOf: Record<Rank, number> = { success: 1, primary: 2, danger: 3 };
  const byId = new Map<string, Rank>();

  const bump = (id: string, rank: Rank) => {
    if (!id || !registry.get(id)) return;
    const prev = byId.get(id);
    if (!prev || rankOf[rank] >= rankOf[prev]) byId.set(id, rank);
  };

  for (const a of props.activityInstances || []) {
    const id = String(pickField(a, 'ActivityId', 'activityId') || '');
    const st = Number(pickField(a, 'ActivityState', 'activityState') || 0);
    if (st === 1 || st === 2) bump(id, 'primary');
    else if (st === 4) bump(id, 'success');
    else if (st === 6 || st === 7) bump(id, 'danger');
  }

  const current = String(props.currentActivityId || '').trim();
  if (current) bump(current, 'primary');

  for (const [id, rank] of byId) {
    canvas.addMarker(id, `sf-highlight-${rank}`);
  }
}

function resolveHoverElement(raw: BpmnLike | null | undefined): BpmnLike | null {
  if (!raw) return null;
  const el = raw.labelTarget || raw;
  if (!el.id || el.waypoints) return null;
  if ((el.type || '') === 'label') return null;
  if (!HOVERABLE_TYPE.test(el.type || '')) return null;
  return el;
}

function elementTitle(el: BpmnLike) {
  const fromBo = String(el.businessObject?.name || '').trim();
  if (fromBo) return fromBo;
  const id = String(el.id || '');
  const hit = (props.activityInstances || []).find(
    (a) => String(pickField(a, 'ActivityId', 'activityId') || '') === id
  );
  const fromInst = String(pickField(hit || {}, 'ActivityName', 'activityName') || '').trim();
  return fromInst || id || '节点';
}

function placeTrack(el: BpmnLike) {
  const host = rootEl.value;
  const registry = viewer.value?.get<ElementRegistry>('elementRegistry');
  if (!host || !registry || !el.id) return;
  const gfx = registry.getGraphics(el.id) as SVGElement | undefined;
  if (!gfx || typeof gfx.getBoundingClientRect !== 'function') return;

  const hostRect = host.getBoundingClientRect();
  const shapeRect = gfx.getBoundingClientRect();
  const popW = Math.min(360, hostRect.width - 16);
  const popH = trackEl.value?.offsetHeight || 220;

  let left = shapeRect.left - hostRect.left + shapeRect.width / 2 - popW / 2;
  let top = shapeRect.bottom - hostRect.top + 10;
  left = Math.max(8, Math.min(left, hostRect.width - popW - 8));
  if (top + popH > hostRect.height - 8) {
    top = shapeRect.top - hostRect.top - popH - 10;
  }
  top = Math.max(8, Math.min(top, hostRect.height - 8));

  trackLeft.value = left;
  trackTop.value = top;
}

function showTrack(el: BpmnLike) {
  cancelHideTrack();
  trackActivityId.value = String(el.id || '');
  trackTitle.value = elementTitle(el);
  trackOpen.value = true;
  requestAnimationFrame(() => placeTrack(el));
}

function hideTrackImmediate() {
  cancelHideTrack();
  trackOpen.value = false;
  trackActivityId.value = '';
  trackTitle.value = '';
}

function scheduleHideTrack() {
  cancelHideTrack();
  hideTimer = setTimeout(() => {
    trackOpen.value = false;
    trackActivityId.value = '';
    trackTitle.value = '';
  }, 180);
}

function cancelHideTrack() {
  if (hideTimer) {
    clearTimeout(hideTimer);
    hideTimer = undefined;
  }
}

function onElementHover(e: { element?: BpmnLike }) {
  const el = resolveHoverElement(e.element);
  if (!el) {
    scheduleHideTrack();
    return;
  }
  showTrack(el);
}

function onElementOut() {
  scheduleHideTrack();
}

function onViewboxChanged() {
  hideTrackImmediate();
}

function unbindHover() {
  if (!boundEventBus) return;
  boundEventBus.off('element.hover', onElementHover);
  boundEventBus.off('element.out', onElementOut);
  boundEventBus.off('canvas.viewbox.changed', onViewboxChanged);
  boundEventBus = null;
}

function bindHover(next: InstanceType<typeof BpmnViewer>) {
  unbindHover();
  const eventBus = next.get<EventBus>('eventBus');
  eventBus.on('element.hover', onElementHover);
  eventBus.on('element.out', onElementOut);
  eventBus.on('canvas.viewbox.changed', onViewboxChanged);
  boundEventBus = eventBus;
}

async function importXml(xml: string | null | undefined) {
  const container = canvasEl.value;
  if (!container) return;
  const revision = ++importRevision;
  destroyViewer();
  needsFit = false;
  loadError.value = '';
  const text = String(xml || '').trim();
  if (!text) {
    isLoading.value = false;
    loadError.value = '暂无流程图数据';
    return;
  }

  isLoading.value = true;
  try {
    const next = new BpmnViewer({
      additionalModules: [MoveCanvasModule],
      container
    });
    viewer.value = next;
    await next.importXML(text);
    if (revision !== importRevision) return;
    const registry = next.get<ElementRegistry>('elementRegistry');
    const hasShape = registry.getAll().some((el) => 'parent' in el && (el as { parent?: unknown }).parent);
    if (!hasShape) {
      destroyViewer();
      loadError.value = '该流程版本没有可显示的图形布局';
      return;
    }
    needsFit = true;
    bindHover(next);
  } catch (e) {
    if (revision !== importRevision) return;
    destroyViewer();
    loadError.value =
      e instanceof Error && e.message === 'no diagram to display'
        ? '该流程版本没有可显示的图形布局'
        : '流程图加载失败，请检查已发布的流程设计';
  } finally {
    if (revision === importRevision) {
      isLoading.value = false;
      if (needsFit) fitViewport();
      applyHighlights();
    }
  }
}

watch(
  () => props.xml,
  (v) => {
    void importXml(v);
  },
  { flush: 'post' }
);

watch(
  () => [props.activityInstances, props.currentActivityId] as const,
  () => applyHighlights(),
  { deep: true }
);

onMounted(() => {
  if (canvasEl.value) {
    resizeObserver = new ResizeObserver(() => {
      if (needsFit) fitViewport();
    });
    resizeObserver.observe(canvasEl.value);
  }
  void importXml(props.xml);
});

onBeforeUnmount(() => {
  resizeObserver?.disconnect();
  destroyViewer();
});
</script>

<style scoped>
.sf-diagram-viewer {
  position: relative;
  height: min(62vh, 560px);
  min-height: 320px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 8px;
  overflow: hidden;
  background: #fafbfc;
}
.sf-diagram-viewer__canvas {
  height: 100%;
  width: 100%;
}
.sf-diagram-viewer__empty {
  position: absolute;
  inset: 0;
  display: flex;
  align-items: center;
  justify-content: center;
  pointer-events: none;
}
.sf-diagram-viewer__zoom {
  position: absolute;
  top: 8px;
  right: 8px;
  display: flex;
  flex-direction: column;
  align-items: flex-end;
  gap: 8px;
  z-index: 3;
}
.sf-diagram-viewer__legend {
  display: flex;
  align-items: center;
  gap: 10px;
  padding: 4px 8px;
  font-size: 12px;
  color: var(--el-text-color-secondary);
  background: rgba(255, 255, 255, 0.92);
  border-radius: 6px;
  border: 1px solid var(--el-border-color-lighter);
}
.sf-diagram-viewer__dot {
  display: inline-block;
  width: 8px;
  height: 8px;
  border-radius: 50%;
  margin-right: 4px;
}
.sf-diagram-viewer__dot--primary {
  background: #409eff;
}
.sf-diagram-viewer__dot--success {
  background: #4eb819;
}
.sf-diagram-viewer__dot--danger {
  background: #f56c6c;
}

.sf-diagram-viewer__track {
  position: absolute;
  z-index: 4;
  width: min(360px, calc(100% - 16px));
  max-height: min(320px, calc(100% - 16px));
  display: flex;
  flex-direction: column;
  background: var(--el-bg-color);
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 8px;
  box-shadow: var(--el-box-shadow-light);
  overflow: hidden;
  pointer-events: auto;
}
.sf-diagram-viewer__track-arrow {
  position: absolute;
  left: 50%;
  top: -6px;
  width: 12px;
  height: 12px;
  margin-left: -6px;
  background: var(--el-bg-color);
  border-left: 1px solid var(--el-border-color-lighter);
  border-top: 1px solid var(--el-border-color-lighter);
  transform: rotate(45deg);
}
.sf-diagram-viewer__track-hd {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 12px;
  padding: 12px 14px;
  border-bottom: 1px solid var(--el-border-color-lighter);
  background: var(--el-fill-color-blank);
  flex: 0 0 auto;
}
.sf-diagram-viewer__track-name {
  font-size: 14px;
  font-weight: 500;
  color: var(--el-text-color-primary);
  line-height: 1.4;
}
.sf-diagram-viewer__track-sub {
  margin-top: 2px;
  font-size: 12px;
  color: var(--el-text-color-secondary);
}
.sf-diagram-viewer__track-tag {
  flex: 0 0 auto;
  font-size: 12px;
  line-height: 1;
  padding: 5px 8px;
  border-radius: 4px;
  border: 1px solid transparent;
}
.sf-diagram-viewer__track-tag--now {
  color: var(--el-color-primary);
  background: var(--el-color-primary-light-9);
  border-color: var(--el-color-primary-light-7);
}
.sf-diagram-viewer__track-tag--ok {
  color: var(--el-color-success);
  background: var(--el-color-success-light-9);
  border-color: var(--el-color-success-light-7);
}
.sf-diagram-viewer__track-tag--warn {
  color: var(--el-color-danger);
  background: var(--el-color-danger-light-9);
  border-color: var(--el-color-danger-light-7);
}
.sf-diagram-viewer__tl {
  list-style: none;
  margin: 0;
  padding: 12px 14px 14px;
  overflow: auto;
  flex: 1 1 auto;
  min-height: 0;
}
.sf-diagram-viewer__tl-item {
  display: grid;
  grid-template-columns: 14px 1fr;
  gap: 10px;
  position: relative;
  padding-bottom: 14px;
}
.sf-diagram-viewer__tl-item:last-child {
  padding-bottom: 0;
}
.sf-diagram-viewer__tl-item:not(:last-child)::before {
  content: '';
  position: absolute;
  left: 6px;
  top: 14px;
  bottom: 0;
  width: 1px;
  background: var(--el-border-color-lighter);
}
.sf-diagram-viewer__tl-dot {
  width: 10px;
  height: 10px;
  margin-top: 4px;
  border-radius: 50%;
  border: 2px solid var(--el-border-color);
  background: var(--el-bg-color);
  z-index: 1;
}
.sf-diagram-viewer__tl-dot--ok {
  border-color: var(--el-color-success);
  background: var(--el-color-success);
}
.sf-diagram-viewer__tl-dot--warn {
  border-color: var(--el-color-danger);
  background: var(--el-color-danger);
}
.sf-diagram-viewer__tl-dot--now {
  border-color: var(--el-color-primary);
  background: var(--el-color-primary);
}
.sf-diagram-viewer__tl-dot--info {
  border-color: var(--el-text-color-secondary);
  background: var(--el-text-color-secondary);
}
.sf-diagram-viewer__tl-row {
  display: flex;
  justify-content: space-between;
  gap: 8px;
  align-items: baseline;
  font-size: 13px;
  color: var(--el-text-color-primary);
}
.sf-diagram-viewer__tl-row time,
.sf-diagram-viewer__tl-meta {
  color: var(--el-text-color-secondary);
  font-size: 12px;
}
.sf-diagram-viewer__tl-comment {
  margin: 4px 0 0;
  padding: 6px 8px;
  border-radius: 4px;
  background: var(--el-fill-color-light);
  color: var(--el-text-color-regular);
  font-size: 12px;
  line-height: 1.5;
  word-break: break-word;
}
.sf-diagram-viewer__track-empty {
  padding: 20px 14px;
  text-align: center;
  color: var(--el-text-color-secondary);
  font-size: 13px;
}

/* bpmn-js markers（非 scoped 挂到画布内） */
.sf-diagram-viewer :deep(.sf-highlight-success.djs-shape .djs-visual > :nth-child(1)) {
  stroke: #4eb819 !important;
  fill: rgba(78, 184, 25, 0.18) !important;
}
.sf-diagram-viewer :deep(.sf-highlight-primary.djs-shape .djs-visual > :nth-child(1)) {
  stroke: #409eff !important;
  fill: rgba(64, 158, 255, 0.22) !important;
}
.sf-diagram-viewer :deep(.sf-highlight-danger.djs-shape .djs-visual > :nth-child(1)) {
  stroke: #f56c6c !important;
  fill: rgba(245, 108, 108, 0.18) !important;
}
</style>
