import { defineConfig } from 'vite'
import vue from '@vitejs/plugin-vue'

export default defineConfig({
  plugins: [vue()],
  server: {
    host: '127.0.0.1',
    strictPort: true,
    port: 1420,
    watch: { ignored: ['**/src-tauri/target/**'] },
  },
  clearScreen: false,
})
