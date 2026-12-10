import { defineConfig } from 'vite';
import vue from '@vitejs/plugin-vue';
import path from 'node:path';

const designerCore = path.resolve(__dirname, '../../../shared/designer-core');

export default defineConfig({
  plugins: [vue()],
  resolve: {
    alias: {
      '@sailflow/designer-core': designerCore,
      '@vue-bpmn/core': path.join(designerCore, 'vue-bpmn/core'),
      '@vue-bpmn/vue': path.join(designerCore, 'vue-bpmn/vue'),
      '@xmldom/xmldom': path.resolve(__dirname, 'node_modules/@xmldom/xmldom/lib/index.js'),
    },
  },
  optimizeDeps: {
    include: ['@xmldom/xmldom'],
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
  },
});
