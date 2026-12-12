<script setup lang="ts">
defineProps<{ title?: string; note?: string }>();
</script>

<template>
  <section class="panel">
    <h2>{{ title || '占位' }}</h2>
    <p>{{ note || '待后续波次实现。' }}</p>
  </section>
</template>

<style scoped>
.panel {
  background: #fff;
  border: 1px dashed #cbd5e1;
  border-radius: 12px;
  padding: 1.25rem;
  color: #64748b;
}
</style>
