<template>
  <div class="menupanel" :class="{ 'menupanel--no-sidebar': !showSidebar }">
    <!-- 无 menu：整栏内容；有 menu：左右 splitter -->
    <template v-if="!showSidebar">
      <div class="menupanel-content-panel menupanel-content-panel--solo">
        <div class="settings-content">
          <div v-if="title || $slots['sidebar-header-extra']" class="sidebar-header sidebar-header--solo">
            <h2 v-if="title" class="sidebar-title">{{ title }}</h2>
            <slot name="sidebar-header-extra" />
          </div>
          <div class="settings-body">
            <KeepAlive v-if="keepAlive && hasContentNamedSlots" :max="maxKeepAlive">
              <MenuPanelPane
                v-if="hasActiveContentSlot"
                :key="modelValue"
                :section="modelValue"
                :item="activeItem"
                :sub-value="subValue"
              />
            </KeepAlive>
            <MenuPanelPane
              v-else-if="hasContentNamedSlots && hasActiveContentSlot"
              :key="modelValue"
              :section="modelValue"
              :item="activeItem"
              :sub-value="subValue"
            />
            <slot v-else />
          </div>
          <div v-if="$slots.footer || $slots['footer-note']" class="settings-footer">
            <slot name="footer-note" />
            <div class="settings-footer-actions">
              <slot name="footer" />
            </div>
          </div>
        </div>
      </div>
    </template>

    <el-splitter v-else layout="horizontal" class="menupanel-splitter">
      <el-splitter-panel
        v-model:size="sidebarSize"
        :min="minSidebarWidth"
        :max="maxSidebarWidth"
        :resizable="resizable"
        class="settings-sidebar menupanel-sidebar"
      >
        <div class="sidebar-header">
          <h2 v-if="title" class="sidebar-title">{{ title }}</h2>
          <slot name="sidebar-header-extra" />
        </div>
        <nav class="settings-nav" :data-guide="navGuide || undefined">
          <slot name="nav">
            <template v-for="group in navGroups" :key="group.key">
              <div class="nav-group-title">{{ group.label }}</div>
              <template v-for="item in group.items" :key="item.key">
                <div
                  :class="['nav-item', {
                    active: modelValue === item.key,
                    'has-submenu': hasChildren(item),
                    expanded: expandedMenus.includes(item.key),
                  }]"
                  :data-guide="navItemGuidePrefix ? `${navItemGuidePrefix}-${item.key}` : undefined"
                  @click="handleNavClick(item)"
                >
                  <slot name="nav-icon" :item="item" :active="modelValue === item.key">
                    <span v-if="item.emoji" class="nav-icon nav-icon-emoji">{{ item.emoji }}</span>
                    <i v-else-if="item.icon" :class="['nav-icon', String(item.icon)]" aria-hidden="true" />
                  </slot>
                  <span class="nav-label">{{ item.label }}</span>
                  <span v-if="showBadge(item)" :class="['nav-badge', item.badgeClass]">{{ item.badge }}</span>
                  <span
                    v-if="hasChildren(item)"
                    class="expand-icon"
                    aria-hidden="true"
                  >{{ expandedMenus.includes(item.key) ? '▾' : '▸' }}</span>
                </div>
                <Transition name="submenu">
                  <div v-if="hasChildren(item) && expandedMenus.includes(item.key)" class="submenu">
                    <div
                      v-for="child in item.children"
                      :key="child.key"
                      :class="['submenu-item', { active: subValue === child.key }]"
                      @click.stop="handleSubMenuClick(item, child.key)"
                    >
                      <span class="submenu-label">{{ child.label }}</span>
                    </div>
                  </div>
                </Transition>
              </template>
            </template>
          </slot>
        </nav>
      </el-splitter-panel>

      <el-splitter-panel :min="240" class="menupanel-content-panel">
        <div class="settings-content">
          <div class="settings-body">
            <KeepAlive v-if="keepAlive && hasContentNamedSlots" :max="maxKeepAlive">
              <MenuPanelPane
                v-if="hasActiveContentSlot"
                :key="modelValue"
                :section="modelValue"
                :item="activeItem"
                :sub-value="subValue"
              />
            </KeepAlive>
            <MenuPanelPane
              v-else-if="hasContentNamedSlots && hasActiveContentSlot"
              :key="modelValue"
              :section="modelValue"
              :item="activeItem"
              :sub-value="subValue"
            />
            <slot v-else />
          </div>
          <div v-if="$slots.footer || $slots['footer-note']" class="settings-footer">
            <slot name="footer-note" />
            <div class="settings-footer-actions">
              <slot name="footer" />
            </div>
          </div>
        </div>
      </el-splitter-panel>
    </el-splitter>
  </div>
</template>

<script lang="ts">
export default { name: 'menupanel' }
</script>

<script setup lang="ts">
import {
  computed,
  defineComponent,
  inject,
  provide,
  ref,
  useSlots,
  watch,
  type PropType,
  type Slot,
  type VNode,
} from 'vue'

export interface MenuPanelNavChild {
  key: string
  label: string
}

export interface MenuPanelNavItem {
  key: string
  label: string
  icon?: string
  emoji?: string
  badge?: number | string | null
  badgeClass?: string
  showZeroBadge?: boolean
  children?: MenuPanelNavChild[]
  [extra: string]: unknown
}

export interface MenuPanelNavGroup {
  key: string
  label: string
  items: MenuPanelNavItem[]
}

const RESERVED_SLOTS = new Set([
  'sidebar-header-extra',
  'nav-icon',
  'nav',
  'footer',
  'footer-note',
  'default',
])

const MENU_PANEL_SLOTS_KEY = Symbol('menupanel-slots')

const MenuPanelPane = defineComponent({
  name: 'MenuPanelPane',
  props: {
    section: { type: String, required: true },
    item: { type: Object as PropType<MenuPanelNavItem | null>, default: null },
    subValue: { type: String, default: '' },
  },
  setup(props) {
    const parentSlots = inject(MENU_PANEL_SLOTS_KEY) as Record<string, Slot | undefined>
    return (): VNode | VNode[] | null => {
      const render = parentSlots?.[props.section]
      if (!render) return null
      const nodes = render({ item: props.item, subValue: props.subValue })
      return nodes?.length ? nodes : null
    }
  },
})

const props = withDefaults(
  defineProps<{
    title?: string
    navGroups?: MenuPanelNavGroup[]
    modelValue?: string
    defaultActive?: string
    subValue?: string
    sidebarWidth?: number
    minSidebarWidth?: number
    maxSidebarWidth?: number
    resizable?: boolean
    keepAlive?: boolean
    maxKeepAlive?: number
    navGuide?: string
    navItemGuidePrefix?: string
  }>(),
  {
    title: '',
    navGroups: () => [],
    modelValue: '',
    defaultActive: '',
    subValue: '',
    sidebarWidth: 208,
    minSidebarWidth: 160,
    maxSidebarWidth: 360,
    resizable: true,
    keepAlive: true,
    maxKeepAlive: undefined,
    navGuide: '',
    navItemGuidePrefix: '',
  },
)

const emit = defineEmits<{
  (e: 'update:modelValue', key: string): void
  (e: 'update:subValue', key: string): void
  (e: 'update:sidebarWidth', width: number): void
  (e: 'sub-select', parentKey: string, childKey: string): void
}>()

const slots = useSlots()
provide(MENU_PANEL_SLOTS_KEY, slots)

const expandedMenus = ref<string[]>([])

/** 无 navGroups 且无 #nav 插槽时收起左栏（单栏表单可不设 menu） */
const showSidebar = computed(() => {
  if (slots.nav) return true
  return (props.navGroups?.length ?? 0) > 0
})

const sidebarSize = computed({
  get: () => props.sidebarWidth,
  set: (value: number | string) => {
    const next = typeof value === 'number' ? value : Number.parseFloat(String(value))
    if (!Number.isFinite(next)) return
    emit('update:sidebarWidth', Math.round(next))
  },
})

function hasChildren(item: MenuPanelNavItem): boolean {
  return !!(item.children && item.children.length > 0)
}

function showBadge(item: MenuPanelNavItem): boolean {
  if (item.badge == null || item.badge === '') return false
  if (typeof item.badge === 'number' && item.badge <= 0) return !!item.showZeroBadge
  return true
}

function flattenItems(groups: MenuPanelNavGroup[]): MenuPanelNavItem[] {
  return groups.flatMap((group) => group.items || [])
}

function findItem(key: string): MenuPanelNavItem | undefined {
  return flattenItems(props.navGroups).find((item) => item.key === key)
}

function resolveDefaultKey(): string {
  if (props.defaultActive && findItem(props.defaultActive)) {
    return props.defaultActive
  }
  return props.navGroups[0]?.items?.[0]?.key || ''
}

function ensureActiveKey() {
  const items = flattenItems(props.navGroups)
  if (!items.length) return

  const current = props.modelValue
  if (current && items.some((item) => item.key === current)) {
    ensureSubValue(findItem(current)!)
    return
  }

  const next = resolveDefaultKey()
  if (next && next !== current) {
    emit('update:modelValue', next)
    const item = findItem(next)
    if (item) ensureSubValue(item, true)
  }
}

function ensureSubValue(item: MenuPanelNavItem, force = false) {
  if (!hasChildren(item)) {
    if (props.subValue) emit('update:subValue', '')
    return
  }
  if (!force && props.subValue && item.children!.some((child) => child.key === props.subValue)) {
    if (!expandedMenus.value.includes(item.key)) {
      expandedMenus.value.push(item.key)
    }
    return
  }
  const first = item.children![0]!.key
  if (!expandedMenus.value.includes(item.key)) {
    expandedMenus.value.push(item.key)
  }
  if (props.subValue !== first) {
    emit('update:subValue', first)
  }
}

const activeItem = computed(() => findItem(props.modelValue) || null)

const hasContentNamedSlots = computed(() =>
  Object.keys(slots).some((name) => !RESERVED_SLOTS.has(name)),
)

const hasActiveContentSlot = computed(() =>
  !!(props.modelValue && slots[props.modelValue]),
)

function handleNavClick(item: MenuPanelNavItem) {
  if (hasChildren(item)) {
    const index = expandedMenus.value.indexOf(item.key)
    if (index > -1) expandedMenus.value.splice(index, 1)
    else expandedMenus.value.push(item.key)
    const firstChild = item.children![0]!.key
    emit('update:subValue', firstChild)
  } else {
    emit('update:subValue', '')
  }
  emit('update:modelValue', item.key)
}

function handleSubMenuClick(item: MenuPanelNavItem, childKey: string) {
  emit('update:modelValue', item.key)
  emit('update:subValue', childKey)
  emit('sub-select', item.key, childKey)
}

watch(
  () => [props.modelValue, props.defaultActive, props.navGroups] as const,
  () => ensureActiveKey(),
  { immediate: true, deep: true },
)

watch(
  () => props.modelValue,
  (key) => {
    const item = key ? findItem(key) : undefined
    if (item && hasChildren(item) && !expandedMenus.value.includes(item.key)) {
      expandedMenus.value.push(item.key)
    }
  },
)
</script>

<style lang="less">
/* minehub 无 TDesign 主题：回退到 Element Plus / 通用 token，与 bidaibuddy 同源结构一致 */
.menupanel {
  --td-bg-color-container: var(--el-bg-color, #fff);
  --td-bg-color-secondarycontainer: var(--el-fill-color-light, #f5f7fa);
  --td-bg-color-container-hover: var(--el-fill-color, #f0f2f5);
  --td-bg-color-settings-modal: var(--el-fill-color-light, #f5f7fa);
  --td-component-stroke: var(--el-border-color-lighter, #ebeef5);
  --td-text-color-primary: var(--el-text-color-primary, #303133);
  --td-text-color-secondary: var(--el-text-color-regular, #606266);
  --td-text-color-placeholder: var(--el-text-color-placeholder, #a8abb2);
  --td-brand-color: var(--el-color-primary, #409eff);
  --td-success-color: var(--el-color-success, #67c23a);
  --td-gray-color-5: var(--el-border-color, #dcdfe6);
  --td-gray-color-6: var(--el-border-color-darker, #c0c4cc);
  --app-text-xs: 12px;
  --app-text-sm: 12px;
  --app-text-md: 13px;
  --app-text-base: 14px;
  --app-text-xl: 16px;
  --app-radius-xs: 4px;
  --app-radius-sm: 6px;
  --app-radius-md: 8px;
  --app-motion-base: 0.2s;

  height: 100%;
  min-height: 0;
  width: 100%;
  display: flex;
  flex-direction: column;
  overflow: hidden;
  background: var(--td-bg-color-container);

  .menupanel-splitter {
    flex: 1;
    min-height: 0;
    height: 100%;
    width: 100%;
  }

  .el-splitter-bar {
    flex: 0 0 1px;
    background: var(--td-component-stroke);

    .el-splitter-bar__dragger-horizontal::before {
      width: 1px;
      background: var(--td-component-stroke);
    }

    &:hover .el-splitter-bar__dragger-horizontal::before,
    &.el-splitter-bar--active .el-splitter-bar__dragger-horizontal::before {
      background: var(--td-brand-color);
    }
  }

  .menupanel-sidebar.settings-sidebar,
  .el-splitter-panel.menupanel-sidebar {
    background-color: var(--td-bg-color-settings-modal, var(--td-bg-color-secondarycontainer));
    border-right: none;
    display: flex !important;
    flex-direction: column;
    overflow: hidden;
    min-width: 0;
  }

  .sidebar-header {
    padding: 16px 14px 12px;
    border-bottom: 1px solid var(--td-component-stroke);
    flex-shrink: 0;
    display: flex;
    align-items: center;
    gap: 8px;
  }

  .sidebar-title {
    margin: 0;
    font-size: var(--app-text-xl);
    font-weight: 600;
    color: var(--td-text-color-primary);
  }

  .settings-nav {
    flex: 1;
    padding: 8px 8px 12px;
    overflow-y: auto;
    min-height: 0;

    &::-webkit-scrollbar {
      width: 6px;
    }

    &::-webkit-scrollbar-track {
      background: var(--td-bg-color-secondarycontainer);
    }

    &::-webkit-scrollbar-thumb {
      background: var(--td-gray-color-5);
      border-radius: 3px;
    }

    &::-webkit-scrollbar-thumb:hover {
      background: var(--td-gray-color-6);
    }
  }

  .nav-group-title {
    padding: 8px 14px 2px;
    color: var(--td-text-color-placeholder);
    font-size: var(--app-text-sm);
    font-weight: 600;
    letter-spacing: 0.02em;
  }

  .settings-nav > .nav-group-title:first-child {
    padding-top: 2px;
  }

  .nav-item {
    display: flex;
    align-items: center;
    padding: 6px 12px;
    margin-bottom: 2px;
    border-radius: var(--app-radius-sm);
    cursor: pointer;
    transition: background-color var(--app-motion-base) ease, color var(--app-motion-base) ease;
    font-size: var(--app-text-base);
    color: var(--td-text-color-primary);
    user-select: none;

    &:hover {
      background-color: var(--td-bg-color-container-hover);
      color: var(--td-text-color-primary);
    }

    &.active {
      background-color: var(--td-bg-color-secondarycontainer);
      color: var(--td-brand-color);
      font-weight: 500;
    }
  }

  .nav-icon {
    margin-right: 9px;
    font-size: var(--app-text-xl);
    flex-shrink: 0;
    display: flex;
    align-items: center;
    justify-content: center;
    color: inherit;

    &.nav-icon-img {
      width: 16px;
      height: 16px;
    }

    &.nav-icon-emoji {
      font-size: var(--app-text-base);
      line-height: 1;
    }
  }

  .nav-label {
    flex: 1;
  }

  .nav-badge {
    flex-shrink: 0;
    margin-left: 2px;
    padding: 0 6px;
    border-radius: var(--app-radius-md);
    background: var(--td-bg-color-secondarycontainer);
    color: var(--td-text-color-secondary);
    font-size: var(--app-text-xs);
    line-height: 16px;
    font-weight: 500;
    text-align: center;

    &.nav-badge-count {
      min-width: 20px;
    }
  }

  .expand-icon {
    margin-left: 4px;
    font-size: var(--app-text-base);
    transition: transform var(--app-motion-base) ease;
  }

  .submenu {
    margin-left: 28px;
    margin-bottom: 3px;
    overflow: hidden;
  }

  .submenu-item {
    padding: 5px 12px;
    margin-bottom: 2px;
    border-radius: var(--app-radius-xs);
    cursor: pointer;
    color: var(--td-text-color-primary);
    font-size: var(--app-text-md);
    transition: all var(--app-motion-base) ease;
    user-select: none;

    &:hover {
      background-color: var(--td-bg-color-container-hover);
      color: var(--td-text-color-primary);
    }

    &.active {
      background-color: var(--td-bg-color-secondarycontainer);
      color: var(--td-brand-color);
      font-weight: 500;
    }
  }

  .submenu-label {
    display: block;
  }

  .submenu-enter-active,
  .submenu-leave-active {
    transition: all var(--app-motion-base) ease;
  }

  .submenu-enter-from {
    opacity: 0;
    max-height: 0;
  }

  .submenu-enter-to {
    opacity: 1;
    max-height: 300px;
  }

  .submenu-leave-from {
    opacity: 1;
    max-height: 300px;
  }

  .submenu-leave-to {
    opacity: 0;
    max-height: 0;
  }

  .menupanel-content-panel {
    min-width: 0;
    min-height: 0;
    display: flex !important;
    flex-direction: column;
    overflow: hidden;
  }

  .menupanel-content-panel--solo {
    flex: 1;
    min-height: 0;
    height: 100%;
    display: flex;
    flex-direction: column;
    overflow: hidden;
  }

  &.menupanel--no-sidebar {
    display: flex;
    flex-direction: column;
  }

  .sidebar-header--solo {
    flex-shrink: 0;
  }

  .settings-content {
    flex: 1;
    display: flex;
    flex-direction: column;
    min-width: 0;
    min-height: 0;
    overflow: hidden;
    background-color: var(--td-bg-color-container);
  }

  .settings-body {
    flex: 1;
    min-height: 0;
    display: flex;
    flex-direction: column;
    overflow-y: auto;

    &::-webkit-scrollbar {
      width: 6px;
    }

    &::-webkit-scrollbar-track {
      background: var(--td-bg-color-container);
    }

    &::-webkit-scrollbar-thumb {
      background: var(--td-gray-color-5);
      border-radius: 3px;
    }

    &::-webkit-scrollbar-thumb:hover {
      background: var(--td-gray-color-6);
    }
  }

  .settings-footer {
    padding: 12px 40px;
    border-top: 1px solid var(--td-component-stroke);
    display: flex;
    align-items: center;
    justify-content: flex-end;
    gap: 16px;
    flex-shrink: 0;
    background-color: var(--td-bg-color-container);
  }

  .settings-footer-note {
    margin: 0;
    margin-right: auto;
    flex: 1;
    min-width: 0;
    display: flex;
    align-items: flex-start;
    gap: 6px;
    font-size: var(--app-text-md);
    line-height: 20px;
    color: var(--td-text-color-secondary);

    strong {
      margin-right: 4px;
      color: var(--td-text-color-primary);
      font-weight: 500;
    }

    &__icon {
      flex-shrink: 0;
      margin-top: 2px;
      font-size: var(--app-text-base);
      color: var(--td-success-color);
    }
  }

  .settings-footer-actions {
    display: flex;
    gap: 12px;
    flex-shrink: 0;
  }
}
</style>
