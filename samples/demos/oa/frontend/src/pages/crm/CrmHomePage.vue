<template>
  <section class="panel">
    <h2>CRM 概览</h2>
    <p>W2：漏斗 CRUD + 合同/回款「草稿 → 提交启流」。</p>
    <ul>
      <li><RouterLink to="/crm/lead">线索</RouterLink> → <RouterLink to="/crm/account">客户</RouterLink> → <RouterLink to="/crm/opp">商机</RouterLink></li>
      <li><RouterLink to="/crm/deal">合同</RouterLink>（草稿再提交）</li>
      <li><RouterLink to="/crm/receipt">回款</RouterLink>（关联合同）</li>
    </ul>
  </section>
</template>

<style scoped>
.panel { background: #fff; border: 1px solid #e5e7eb; border-radius: 12px; padding: 1.25rem; }
a { color: #2563eb; }
</style>
