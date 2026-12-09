import { createApp } from 'vue'
import { createPinia } from 'pinia'
import ElementPlus from 'element-plus'
import * as ElementPlusIconsVue from '@element-plus/icons-vue'
import zhCn from 'element-plus/es/locale/lang/zh-cn'
import App from './App.vue'
import router from './router'
import { initTheme, refreshTheme } from '@/composables/useTheme'
import { initEmojiFallbackHandler } from '@/utils/emojiConverter'
import { recoverFromChunkLoadError } from '@/utils/chunkLoadRecovery'
import { initActionTooltips } from '@/utils/actionTooltip'
import 'element-plus/dist/index.css'
import 'element-plus/theme-chalk/dark/css-vars.css'
import './assets/main.css'

window.addEventListener('vite:preloadError', (event) => {
  event.preventDefault()
  const preloadError = event as Event & { payload?: unknown }
  recoverFromChunkLoadError(preloadError.payload ?? event)
})

const app = createApp(App)
const pinia = createPinia()

for (const [key, component] of Object.entries(ElementPlusIconsVue)) {
  app.component(key, component)
}

initEmojiFallbackHandler()
const hideActionTooltip = initActionTooltips()
initTheme()

app.use(pinia)
app.use(router)
app.use(ElementPlus, { locale: zhCn })

router.afterEach(hideActionTooltip)
app.mount('#app')
refreshTheme()
