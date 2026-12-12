import { createApp } from 'vue';
import { createRouter, createWebHashHistory } from 'vue-router';
import ElementPlus from 'element-plus';
import 'element-plus/dist/index.css';
import App from './App.vue';
import LoginPage from './pages/LoginPage.vue';
import ShellLayout from './pages/ShellLayout.vue';
import HomePage from './pages/HomePage.vue';
import TimeOffListPage from './pages/TimeOffListPage.vue';
import TimeOffCreatePage from './pages/TimeOffCreatePage.vue';
import TimeOffDetailPage from './pages/TimeOffDetailPage.vue';
import StartCenterPage from './pages/StartCenterPage.vue';
import MinePage from './pages/MinePage.vue';
import TodoPage from './pages/TodoPage.vue';
import DonePage from './pages/DonePage.vue';
import CopytoPage from './pages/CopytoPage.vue';
import HandlePage from './pages/HandlePage.vue';
import DesignerPage from './pages/DesignerPage.vue';
import CrmHomePage from './pages/crm/CrmHomePage.vue';
import LeadPage from './pages/crm/LeadPage.vue';
import AccountPage from './pages/crm/AccountPage.vue';
import ContactPage from './pages/crm/ContactPage.vue';
import OppPage from './pages/crm/OppPage.vue';
import DealListPage from './pages/crm/DealListPage.vue';
import DealEditPage from './pages/crm/DealEditPage.vue';
import ReceiptListPage from './pages/crm/ReceiptListPage.vue';
import ReceiptEditPage from './pages/crm/ReceiptEditPage.vue';
import ErpHomePage from './pages/erp/ErpHomePage.vue';
import ErpMastersPage from './pages/erp/ErpMastersPage.vue';
import ErpBillListPage from './pages/erp/ErpBillListPage.vue';
import ErpBillEditPage from './pages/erp/ErpBillEditPage.vue';
import { useSession } from './composables/useSession';

const router = createRouter({
  history: createWebHashHistory(),
  routes: [
    { path: '/login', component: LoginPage },
    {
      path: '/',
      component: ShellLayout,
      children: [
        { path: '', component: HomePage },
        { path: 'wf/start', component: StartCenterPage },
        { path: 'wf/mine', component: MinePage },
        { path: 'wf/todo', component: TodoPage },
        { path: 'wf/done', component: DonePage },
        { path: 'wf/copyto', component: CopytoPage },
        { path: 'wf/handle', component: HandlePage },
        { path: 'wf/designer', component: DesignerPage },
        { path: 'oa/timeoff', component: TimeOffListPage },
        { path: 'oa/timeoff/create', component: TimeOffCreatePage },
        { path: 'oa/timeoff/detail', component: TimeOffDetailPage },
        { path: 'crm', component: CrmHomePage },
        { path: 'crm/lead', component: LeadPage },
        { path: 'crm/account', component: AccountPage },
        { path: 'crm/contact', component: ContactPage },
        { path: 'crm/opp', component: OppPage },
        { path: 'crm/deal', component: DealListPage },
        { path: 'crm/deal/edit', component: DealEditPage },
        { path: 'crm/receipt', component: ReceiptListPage },
        { path: 'crm/receipt/edit', component: ReceiptEditPage },
        { path: 'erp', component: ErpHomePage },
        { path: 'erp/masters', component: ErpMastersPage },
        { path: 'erp/:kind/edit', component: ErpBillEditPage },
        { path: 'erp/:kind', component: ErpBillListPage },
      ],
    },
  ],
});

router.beforeEach((to) => {
  const { isLoggedIn } = useSession();
  if (to.path !== '/login' && !isLoggedIn.value) return '/login';
  if (to.path === '/login' && isLoggedIn.value) return '/';
  return true;
});

createApp(App).use(router).use(ElementPlus).mount('#app');
