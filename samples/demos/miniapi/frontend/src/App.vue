<template>
  <div class="app">
    <header class="bar">
      <strong>sailflow · miniapi</strong>
      <nav>
        <RouterLink to="/start">发起</RouterLink>
        <RouterLink to="/todo">我的待办</RouterLink>
        <RouterLink to="/done">我的已办</RouterLink>
        <RouterLink to="/designer">设计器</RouterLink>
      </nav>
    </header>
    <main>
      <RouterView />
    </main>
  </div>
</template>

<style>
:root {
  color-scheme: light;
  font-family: "Segoe UI", "PingFang SC", sans-serif;
  color: #1f2937;
  background: #f3f4f6;
}
body { margin: 0; }
.app { min-height: 100vh; display: flex; flex-direction: column; }
.bar {
  display: flex; gap: 1.5rem; align-items: center;
  padding: 0.75rem 1.25rem; background: #111827; color: #f9fafb;
}
.bar a { color: #d1d5db; margin-right: 1rem; text-decoration: none; }
.bar a.router-link-active { color: #fff; font-weight: 600; }
main { flex: 1; padding: 1rem; }
button, select, input {
  font: inherit; padding: 0.35rem 0.7rem; border-radius: 6px;
  border: 1px solid #cbd5e1; background: #fff;
}
button { cursor: pointer; background: #2563eb; color: #fff; border-color: #2563eb; }
button.secondary { background: #fff; color: #111827; }
.panel {
  background: #fff; border: 1px solid #e5e7eb; border-radius: 10px;
  padding: 1rem; margin-bottom: 1rem;
}
.row { display: flex; gap: 0.75rem; flex-wrap: wrap; align-items: center; margin-bottom: 0.75rem; }
.msg { white-space: pre-wrap; font-size: 0.9rem; color: #374151; }
.err { color: #b91c1c; }
</style>
