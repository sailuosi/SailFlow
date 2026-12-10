import { createApp } from 'vue';
import { createRouter, createWebHashHistory } from 'vue-router';
import ElementPlus from 'element-plus';
import 'element-plus/dist/index.css';
import App from './App.vue';
import DesignerShell from './pages/DesignerShell.vue';
import StartShell from './pages/StartShell.vue';
import TodoPage from './pages/TodoPage.vue';
import DonePage from './pages/DonePage.vue';
import HandlePage from './pages/HandlePage.vue';

const router = createRouter({
  history: createWebHashHistory(),
  routes: [
    { path: '/', redirect: '/todo' },
    { path: '/run', redirect: '/start' },
    { path: '/start', component: StartShell },
    { path: '/todo', component: TodoPage },
    { path: '/done', component: DonePage },
    { path: '/handle', component: HandlePage },
    { path: '/designer', component: DesignerShell },
  ],
});

createApp(App).use(router).use(ElementPlus).mount('#app');
