<template>
  <div class="oa-mail-shell">
    <aside class="oa-mail-nav">
      <el-button class="oa-mail-nav__compose" type="primary" :disabled="composeDisabled" @click="$emit('compose')">
        写信
      </el-button>

      <div class="oa-mail-nav__section">
        <button
          v-for="f in systemFolders"
          :key="f.key"
          type="button"
          class="oa-mail-nav__item"
          :class="{ 'is-active': modelValue === f.key }"
          @click="select(f.key)"
        >
          <span class="oa-mail-nav__label">{{ f.label }}</span>
          <span v-if="badgeOf(f)" class="oa-mail-nav__badge">{{ badgeOf(f) }}</span>
        </button>
      </div>

      <div class="oa-mail-nav__group-title">我的文件夹</div>
      <div class="oa-mail-nav__section">
        <button
          type="button"
          class="oa-mail-nav__item"
          :class="{ 'is-active': modelValue === 'attach' }"
          @click="select('attach')"
        >
          <span class="oa-mail-nav__label">附件</span>
        </button>
        <button
          v-if="showSettings"
          type="button"
          class="oa-mail-nav__item"
          :class="{ 'is-active': modelValue === 'settings' }"
          @click="select('settings')"
        >
          <span class="oa-mail-nav__label">邮箱设置</span>
        </button>
      </div>

      <div v-if="$slots.navExtra" class="oa-mail-nav__extra">
        <slot name="navExtra" />
      </div>
    </aside>

    <section class="oa-mail-main">
      <header v-if="$slots.header" class="oa-mail-main__header">
        <slot name="header" />
      </header>
      <div class="oa-mail-main__body">
        <slot />
      </div>
    </section>
  </div>
</template>

<script setup>
defineOptions({ name: 'OaMailShell' });

const props = defineProps({
  modelValue: { type: String, default: 'inbox' },
  stats: { type: Object, default: () => ({}) },
  showSettings: { type: Boolean, default: false },
  composeDisabled: { type: Boolean, default: false }
});

const emit = defineEmits(['update:modelValue', 'compose']);

const systemFolders = [
  { key: 'inbox', label: '收件箱', badgeKey: 'inboxUnread' },
  { key: 'draft', label: '草稿箱', badgeKey: 'draftTotal' },
  { key: 'outbox', label: '已发送', badgeKey: 'outboxTotal' },
  { key: 'trash', label: '垃圾箱', badgeKey: 'trashTotal' }
];

function badgeOf(f) {
  const s = props.stats || {};
  const n = s[f.badgeKey] ?? s[f.badgeKey?.[0]?.toUpperCase() + f.badgeKey?.slice(1)];
  if (f.key === 'inbox') {
    const unread = s.inboxUnread ?? s.InboxUnread ?? 0;
    return unread > 0 ? unread : '';
  }
  return '';
}

function select(key) {
  emit('update:modelValue', key);
}
</script>

<style scoped>
.oa-mail-shell {
  display: flex;
  flex: 1;
  min-height: 0;
  height: 100%;
  border: 1px solid var(--el-border-color);
  border-radius: 8px;
  overflow: hidden;
  background: rgb(var(--container-bg-color));
}

.oa-mail-nav {
  width: 200px;
  flex-shrink: 0;
  display: flex;
  flex-direction: column;
  gap: 4px;
  padding: 12px 10px;
  background: color-mix(in srgb, rgb(var(--layout-bg-color)) 88%, rgb(var(--primary-color)) 12%);
  border-right: 1px solid var(--el-border-color);
}

.oa-mail-nav__compose {
  width: 100%;
  margin-bottom: 8px;
}

.oa-mail-nav__group-title {
  margin: 12px 8px 4px;
  font-size: 12px;
  color: var(--el-text-color-secondary);
}

.oa-mail-nav__section {
  display: flex;
  flex-direction: column;
  gap: 2px;
}

.oa-mail-nav__item {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
  width: 100%;
  border: 0;
  background: transparent;
  border-radius: 6px;
  padding: 8px 10px;
  cursor: pointer;
  color: rgb(var(--base-text-color));
  text-align: left;
}

.oa-mail-nav__item:hover {
  background: color-mix(in srgb, rgb(var(--primary-color)) 10%, transparent);
}

.oa-mail-nav__item.is-active {
  background: color-mix(in srgb, rgb(var(--primary-color)) 16%, transparent);
  color: rgb(var(--primary-color));
  font-weight: 600;
}

.oa-mail-nav__badge {
  min-width: 20px;
  padding: 0 6px;
  border-radius: 10px;
  font-size: 12px;
  line-height: 18px;
  text-align: center;
  background: color-mix(in srgb, rgb(var(--primary-color)) 18%, transparent);
  color: rgb(var(--primary-color));
}

.oa-mail-nav__extra {
  margin-top: auto;
  padding-top: 12px;
}

.oa-mail-main {
  flex: 1;
  min-width: 0;
  display: flex;
  flex-direction: column;
  background: rgb(var(--container-bg-color));
}

.oa-mail-main__header {
  flex-shrink: 0;
  padding: 8px 12px;
  border-bottom: 1px solid var(--el-border-color);
}

.oa-mail-main__body {
  flex: 1;
  min-height: 0;
  display: flex;
  flex-direction: column;
  overflow: hidden;
}

html.dark .oa-mail-shell {
  border-color: var(--el-border-color-darker);
}

html.dark .oa-mail-nav {
  background: color-mix(in srgb, rgb(var(--layout-bg-color)) 92%, rgb(var(--primary-color)) 8%);
  border-right-color: var(--el-border-color-darker);
}
</style>
