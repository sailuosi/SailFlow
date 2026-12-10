import { createApp } from 'vue';
import { createRouter, createWebHashHistory } from 'vue-router';
import ElementPlus from 'element-plus';
import 'element-plus/dist/index.css';
import App from './App.vue';
import DesignerShell from './pages/DesignerShell.vue';
import RunShell from './pages/RunShell.vue';

const router = createRouter({
  history: createWebHashHistory(),
  routes: [
    { path: '/', redirect: '/run' },
    { path: '/run', component: RunShell },
    { path: '/designer', component: DesignerShell },
  ],
});

createApp(App).use(router).use(ElementPlus).mount('#app');
