import { defineConfig } from 'vite';
import vue from '@vitejs/plugin-vue';
import path from 'node:path';

const designerCore = path.resolve(__dirname, '../../../shared/designer-core');
const nm = (name: string) => path.resolve(__dirname, 'node_modules', name);

export default defineConfig({
  plugins: [vue()],
  resolve: {
    alias: [
      {
        find: /^@sail\/(.*)$/,
        replacement: path.join(designerCore, '$1'),
      },
      {
        find: '@sailflow/designer-core',
        replacement: designerCore,
      },
      {
        find: '@vue-bpmn/core',
        replacement: path.join(designerCore, 'vue-bpmn/core'),
      },
      {
        find: '@vue-bpmn/vue',
        replacement: path.join(designerCore, 'vue-bpmn/vue'),
      },
      {
        find: '@xmldom/xmldom',
        replacement: path.resolve(__dirname, 'node_modules/@xmldom/xmldom/lib/index.js'),
      },
      {
        find: 'bpmn-js/lib/util/ModelUtil',
        replacement: path.join(designerCore, 'shims/bpmn-js-ModelUtil.ts'),
      },
      {
        find: 'bpmn-js-properties-panel',
        replacement: path.join(designerCore, 'shims/bpmn-js-properties-panel.ts'),
      },
      {
        find: '@sail/bpmn/createModeler',
        replacement: path.join(designerCore, 'shims/createModeler-lite.ts'),
      },
      {
        find: /^bpmn-js\/(.*)$/,
        replacement: path.join(designerCore, 'shims/bpmn-js-empty.ts'),
      },
      {
        find: 'bpmn-js',
        replacement: path.join(designerCore, 'shims/bpmn-js-empty.ts'),
      },
      {
        find: 'bpmn-js-token-simulation',
        replacement: path.join(designerCore, 'shims/bpmn-js-empty.ts'),
      },

      {
        find: '@/ui/panels/navpanel.vue',
        replacement: path.join(designerCore, 'shims/ui/panels/navpanel.vue'),
      },
      { find: 'element-plus', replacement: nm('element-plus') },
      { find: '@element-plus/icons-vue', replacement: nm('@element-plus/icons-vue') },
      { find: 'mitt', replacement: nm('mitt') },
      { find: 'vue', replacement: nm('vue') },
      { find: 'vue-draggable-plus', replacement: nm('vue-draggable-plus') },
      { find: 'highlight.js', replacement: nm('highlight.js') },
      { find: 'steady-xml', replacement: nm('steady-xml') },
    ],
  },
  optimizeDeps: {
    include: [
      '@xmldom/xmldom',
      'element-plus',
      '@element-plus/icons-vue',
      'mitt',
      'vue-draggable-plus',
      'highlight.js',
      'steady-xml',
    ],
  },


  server: {
    port: 5178,
    proxy: {
      '/api': 'http://127.0.0.1:5188',
    },
    fs: {
      allow: [path.resolve(__dirname, '../../..')],
    },
  },
  build: {
    outDir: path.resolve(__dirname, '../backend/wwwroot'),
    emptyOutDir: true,
    commonjsOptions: {
      include: [/node_modules/, /designer-core/],
    },
  },
});
