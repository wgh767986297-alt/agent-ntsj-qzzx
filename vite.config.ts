// vite.config.ts
import { defineConfig, loadEnv } from 'vite'
import vue from '@vitejs/plugin-vue'
import { fileURLToPath, URL } from 'node:url'

export default defineConfig(({ mode }) => {
  // 加载环境变量
  const env = loadEnv(mode, process.cwd(), '')

  return {
    publicDir: 'public', // 确保这个配置存在
    plugins: [
      vue({
        template: {
          compilerOptions: {
            isCustomElement: (tag) => tag === 'micro-app',
          },
        },
      }),
    ],
    resolve: {
      alias: {
        '@': fileURLToPath(new URL('./src', import.meta.url)),
      },
    },
    build: {
      // ✅ 关键配置：禁用 base64 内联，所有图片资源都作为独立文件打包
      // 原因：避免内网环境中 base64 导致的兼容性问题、JS 文件体积过大和缓存策略失效
      assetsInlineLimit: 0,

      // ✅ 确保静态资源输出到独立目录
      assetsDir: 'assets',

      // ✅ 生成稳定的文件名（包含 hash）
      rollupOptions: {
        output: {
          assetFileNames: 'assets/[name].[hash][extname]',
        },
      },
    },
    server: {
      host: '0.0.0.0',
      port: 5173,
      strictPort: false,
      watch: {
        ignored: [
          '**/.codex-tmp/**',
          '**/desktop-pet/dist/**',
          '**/desktop-pet/src-tauri/target/**',
        ],
      },
      proxy: {
        '^/minio(/.*)?$': {
          target: 'http://10.36.9.182:9000',
          changeOrigin: true,
          rewrite: (path) => path.replace(/^\/minio/, ''),
        },
        '^/tts(?:\\?|$)': {
          target: env.VITE_TTS_PROXY_TARGET || 'http://10.36.1.163:9880',
          changeOrigin: true,
        },
        '^/serverApi(/.*)?$': {
          target: env.VITE_PARSE_API_PROXY_TARGET || 'http://127.0.0.1:8001',
          changeOrigin: true,
          secure: false,
          rewrite: (path) => path.replace(/^\/serverApi/, ''),
        },
        // 🔑 关键：使用正则表达式 + 精确匹配（避免 /apiaixxx 误匹配）
        '^/apiAI(/.*)?$': {
          target: env.VITE_CHAT_API_BASE || 'http://192.168.124.7:18789',
          changeOrigin: true,
          secure: false,
          // ✨ 重写逻辑：保留单斜杠，避免空路径问题
          rewrite: (path) => path.replace(/^\/apiAI(?:\/|$)/, '/'),
        },
        // ✅ 新增：聊天 API 代理
        '^/chatApi(/.*)?$': {
          target: 'http://10.32.71.223:19000',
          changeOrigin: true,
          secure: false,
          rewrite: (path) => path.replace(/^\/chatApi/, ''),
        },
        '^/knowledgeApi(/.*)?$': {
          target: env.VITE_KNOWLEDGE_PROXY_TARGET || 'http://0.0.0.0:18080',
          changeOrigin: true,
          secure: false,
          rewrite: (path) => path.replace(/^\/knowledgeApi/, ''),
        },
        '^/asrWs(/.*)?$': {
          target: env.VITE_ASR_PROXY_TARGET || 'ws://10.36.9.180:9992',
          ws: true,
          changeOrigin: true,
          rewrite: (path) => path.replace(/^\/asrWs/, ''),
        },
        // ✅ 本地 API 代理（用于登录等接口）
        '^/localApi(/.*)?$': {
          target: 'http://192.168.124.6:19000',
          changeOrigin: true,
          secure: false,
          rewrite: (path) => path.replace(/^\/localApi/, ''),
        },
        '^/qbpt(/.*)?$': {
          target: env.VITE_QBPT_PROXY_TARGET || 'https://50.18.22.180:815',
          changeOrigin: true,
          secure: false,
        },
        '^/authApi(/.*)?$': {
          target: 'http://10.32.71.224:8080',
          changeOrigin: true,
          secure: false,
          rewrite: (path) => path.replace(/^\/authApi/, ''),
        },
      },
    },
  }
})
