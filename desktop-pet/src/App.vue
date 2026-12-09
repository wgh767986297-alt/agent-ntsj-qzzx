<script setup lang="ts">
import { computed, nextTick, onMounted, onUnmounted, ref, watch } from 'vue'
import { listen, type UnlistenFn } from '@tauri-apps/api/event'
import { getCurrentWindow } from '@tauri-apps/api/window'
import { native } from './native'
import type { PetAction, PetSettings } from './types'

type PetVisualState = 'idle' | 'greeting' | 'thinking' | 'answering' | 'success' | 'explaining' | 'error'

const PET_IMAGES: Record<PetVisualState, string> = {
  idle: '/pets/companion/idle.gif',
  greeting: '/pets/companion/greeting.gif',
  thinking: '/pets/companion/analyzing.gif',
  answering: '/pets/companion/analyzing.gif',
  success: '/pets/companion/idle.gif',
  explaining: '/pets/companion/explaining.gif',
  error: '/pets/companion/idle.gif',
}

const GREETING_DURATION_MS = 3840
const MIN_THINKING_DURATION_MS = 2200
const GREETING_ONCE_IMAGE = '/pets/companion/greeting-once.gif'

const windowKind = new URLSearchParams(location.search).get('window')
const isSettingsWindow = windowKind === 'settings'
const isMenuWindow = windowKind === 'menu'
document.documentElement.dataset.window = windowKind ?? 'pet'
const settings = ref<PetSettings | null>(null)
const form = ref<PetSettings | null>(null)
const error = ref('')
const notice = ref('')
const petState = ref<PetVisualState>('idle')
const selectedAction = ref<PetAction | null>(null)
const actionOptions: { value: PetAction | null; label: string }[] = [
  { value: 'idle', label: '默认对讲机' },
  { value: 'greeting', label: '敬礼' },
  { value: 'explaining', label: '讲解说明' },
  { value: 'thinking', label: '翻书研判' },
  { value: null, label: '跟随问答自动切换' },
]
const image = ref<HTMLImageElement | null>(null)
const start = ref<{ x: number; y: number; time: number } | null>(null)
const isSaving = ref(false)
const isLoadingSettings = ref(isSettingsWindow || isMenuWindow)
const allowHttp = ref(false)
let dragging = false
let positionTimer: number | undefined
let petStateTimer: number | undefined
let targetPetState: PetVisualState = 'idle'
let thinkingStartedAt: number | undefined
let thinkingPlayback = 0
let disposed = false
let unlisten: UnlistenFn | undefined
let unlistenError: UnlistenFn | undefined
let unlistenMoved: UnlistenFn | undefined
let unlistenChatState: UnlistenFn | undefined
let unlistenAction: UnlistenFn | undefined

const httpOrigin = computed(() => getHttpOrigin(form.value?.targetUrl ?? ''))
const isHttpTarget = computed(() => Boolean(httpOrigin.value))
const visualState = computed(() =>
  petState.value === 'explaining' ? 'explaining' : selectedAction.value ?? petState.value,
)
const petImage = computed(() =>
  !selectedAction.value && visualState.value === 'greeting'
    ? GREETING_ONCE_IMAGE
    : PET_IMAGES[visualState.value],
)
const petAlt = computed(() => ({
  idle: '情指助手桌宠，待命中',
  greeting: '情指助手桌宠，正在敬礼',
  thinking: '情指助手桌宠，正在研判',
  answering: '情指助手桌宠，正在研判',
  success: '情指助手桌宠，已恢复待命',
  explaining: '情指助手桌宠，正在讲解',
  error: '情指助手桌宠，已恢复待命',
})[visualState.value])

function explainError(value: unknown): string {
  return value instanceof Error ? value.message : String(value)
}

function cloneSettings(value: PetSettings): PetSettings {
  return {
    ...value,
    lastPosition: value.lastPosition ? { ...value.lastPosition } : undefined,
  }
}

function getHttpOrigin(value: string): string {
  try {
    const url = new URL(value)
    return url.protocol === 'http:' ? url.origin : ''
  } catch {
    return ''
  }
}

function toggleHttp(event: Event) {
  if (!form.value) return
  allowHttp.value = (event.target as HTMLInputElement).checked
  form.value.allowHttpOrigin = allowHttp.value ? httpOrigin.value : ''
}

function withTimeout<T>(promise: Promise<T>, timeout = 5000): Promise<T> {
  return new Promise<T>((resolve, reject) => {
    const timer = window.setTimeout(
      () => reject(new Error('读取设置超时，请确认桌宠程序已正常启动')),
      timeout,
    )
    promise.then(
      (value) => { window.clearTimeout(timer); resolve(value) },
      (cause) => { window.clearTimeout(timer); reject(cause) },
    )
  })
}

async function refreshSettings() {
  error.value = ''
  isLoadingSettings.value = true
  try {
    const next = await withTimeout(native.getSettings())
    settings.value = next
    form.value = cloneSettings(next)
    allowHttp.value = Boolean(next.allowHttpOrigin)
    notice.value = settings.value.windowMode === 'desktop' ? '桌宠将显示在 Windows 桌面层，普通窗口会覆盖它。' : ''
  } finally {
    isLoadingSettings.value = false
  }
}

function isThinkingState(state: PetVisualState) {
  return state === 'thinking' || state === 'answering'
}

async function waitForPetImage() {
  await nextTick()
  if (!selectedAction.value) await image.value?.decode?.().catch(() => undefined)
}

async function startThinkingPlayback(playback: number) {
  await waitForPetImage()
  if (disposed || playback !== thinkingPlayback || !isThinkingState(petState.value)) return
  thinkingStartedAt = performance.now()
  applyTargetPetState()
}

function showPetState(state: PetVisualState) {
  const startsThinking = isThinkingState(state) && !isThinkingState(petState.value)
  petState.value = state
  if (startsThinking) {
    thinkingStartedAt = undefined
    void startThinkingPlayback(++thinkingPlayback)
  }
}

function applyTargetPetState() {
  window.clearTimeout(petStateTimer)
  const finishesThinking =
    (targetPetState === 'idle' || targetPetState === 'success') && isThinkingState(petState.value)
  if (finishesThinking) {
    if (thinkingStartedAt === undefined) return
    const remaining = thinkingStartedAt + MIN_THINKING_DURATION_MS - performance.now()
    if (remaining > 0) {
      petStateTimer = window.setTimeout(applyTargetPetState, remaining)
      return
    }
  }
  showPetState(targetPetState)
}

let greetingPlayback = 0

async function setPetState(state: PetVisualState) {
  if (state === 'greeting') {
    if (petState.value === 'greeting') return
    window.clearTimeout(petStateTimer)
    targetPetState = 'thinking'
    showPetState('greeting')
    const playback = ++greetingPlayback
    await waitForPetImage()
    if (disposed || playback !== greetingPlayback) return
    petStateTimer = window.setTimeout(() => {
      // 即使回答已经结束，也先留出一段可见的翻书动作。
      const next = targetPetState
      showPetState(next === 'explaining' || next === 'error' ? next : 'thinking')
      applyTargetPetState()
    }, GREETING_DURATION_MS)
    return
  }

  targetPetState = state
  if (state === 'explaining') greetingPlayback += 1
  if (petState.value !== 'greeting' || state === 'explaining') applyTargetPetState()
}

function isPetVisualState(value: string): value is PetVisualState {
  return ['idle', 'greeting', 'thinking', 'answering', 'success', 'explaining', 'error'].includes(value)
}

function opaqueAt(event: MouseEvent): boolean {
  const element = image.value
  if (!element?.complete || !element.naturalWidth) return false
  const rect = element.getBoundingClientRect()
  const x = Math.floor((event.clientX - rect.left) * element.naturalWidth / rect.width)
  const y = Math.floor((event.clientY - rect.top) * element.naturalHeight / rect.height)
  if (x < 0 || y < 0 || x >= element.naturalWidth || y >= element.naturalHeight) return false
  const canvas = document.createElement('canvas')
  canvas.width = 1
  canvas.height = 1
  const context = canvas.getContext('2d')
  if (!context) return false
  context.drawImage(element, x, y, 1, 1, 0, 0, 1, 1)
  return context.getImageData(0, 0, 1, 1).data[3] > 35
}

function onMouseDown(event: MouseEvent) {
  if (event.button !== 0 || !opaqueAt(event)) return
  start.value = { x: event.screenX, y: event.screenY, time: Date.now() }
  dragging = false
}

async function onMouseMove(event: MouseEvent) {
  if (!start.value || dragging) return
  const distance = Math.hypot(event.screenX - start.value.x, event.screenY - start.value.y)
  if (distance < 8) return
  dragging = true
  try {
    await getCurrentWindow().startDragging()
  } catch (cause) { error.value = explainError(cause) }
}

async function onMouseUp(event: MouseEvent) {
  if (!start.value || event.button !== 0) return
  const origin = start.value
  start.value = null
  if (dragging || Math.hypot(event.screenX - origin.x, event.screenY - origin.y) >= 8) return
  if (Date.now() - origin.time > 700) return
  error.value = ''
  try { await native.openProject() } catch (cause) { error.value = explainError(cause) }
}

async function onContextMenu(event: MouseEvent) {
  event.preventDefault()
  if (!opaqueAt(event)) return
  try { await native.showPetMenu() } catch (cause) { error.value = explainError(cause) }
}

async function chooseBrowser() {
  if (!form.value) return
  try {
    const selected = await native.chooseBrowser()
    if (selected) form.value.customBrowserPath = selected
  } catch (cause) { error.value = explainError(cause) }
}

async function save(closeAfterSave = true): Promise<boolean> {
  if (!form.value || isSaving.value) return false
  error.value = ''
  form.value.allowHttpOrigin = allowHttp.value ? httpOrigin.value : ''
  isSaving.value = true
  try {
    settings.value = await native.saveSettings(form.value)
    form.value = cloneSettings(settings.value)
    notice.value = settings.value.windowMode === 'desktop' ? '已切换到 Windows 桌面层。' : '设置已保存。'
    if (closeAfterSave && isSettingsWindow) await getCurrentWindow().hide()
    return true
  } catch (cause) {
    error.value = explainError(cause)
    return false
  } finally {
    isSaving.value = false
  }
}

async function runMenuAction(action: 'open' | 'settings' | 'desktop' | 'float' | 'hide' | 'exit') {
  error.value = ''
  try {
    await native.runMenuAction(action)
  } catch (cause) {
    error.value = explainError(cause)
  }
}

async function selectAction(action: PetAction | null) {
  error.value = ''
  try {
    await native.setPetAction(action)
  } catch (cause) {
    error.value = explainError(cause)
  }
}

function onWindowKeydown(event: KeyboardEvent) {
  if (isMenuWindow && event.key === 'Escape') void native.hidePetMenu()
}

watch(() => form.value?.targetUrl, () => {
  if (!form.value) return
  if (!isHttpTarget.value) {
    allowHttp.value = false
    form.value.allowHttpOrigin = ''
  } else if (allowHttp.value) {
    form.value.allowHttpOrigin = httpOrigin.value
  }
})

onMounted(async () => {
  if (!isSettingsWindow) {
    unlistenAction = await listen<PetAction | null>('pet-action-changed', (event) => {
      selectedAction.value = event.payload
    })
    try { selectedAction.value = await native.getPetAction() } catch (cause) { error.value = explainError(cause) }
  }
  if (isSettingsWindow || isMenuWindow) {
    try { await refreshSettings() } catch (cause) { error.value = explainError(cause) }
  }
  if (!isSettingsWindow && !isMenuWindow) {
    new Set([...Object.values(PET_IMAGES), GREETING_ONCE_IMAGE]).forEach((src) => {
      const preload = new Image()
      preload.src = src
    })
    unlistenMoved = await getCurrentWindow().onMoved(() => {
      window.clearTimeout(positionTimer)
      positionTimer = window.setTimeout(() => { void native.savePosition() }, 250)
    })
    unlistenChatState = await listen<string>('pet-chat-state', (event) => {
      if (isPetVisualState(event.payload)) void setPetState(event.payload)
    })
  }
  unlisten = await listen('pet-settings-changed', () => {
    if (isSettingsWindow || isMenuWindow) {
      void refreshSettings().catch((cause) => { error.value = explainError(cause) })
    }
  })
  unlistenError = await listen<string>('pet-error', (event) => { error.value = event.payload })
  if (!isSettingsWindow && !isMenuWindow) {
    await image.value?.decode?.().catch(() => undefined)
    try { await native.petReady() } catch (cause) { error.value = explainError(cause) }
  }
  window.addEventListener('keydown', onWindowKeydown)
})

onUnmounted(() => {
  disposed = true
  window.clearTimeout(positionTimer)
  window.clearTimeout(petStateTimer)
  unlisten?.()
  unlistenError?.()
  unlistenMoved?.()
  unlistenChatState?.()
  unlistenAction?.()
  window.removeEventListener('keydown', onWindowKeydown)
})
</script>

<template>
  <main v-if="isSettingsWindow" class="settings">
    <header class="settings-header">
      <div>
        <h1>桌宠设置</h1>
        <p class="subtitle">配置点击桌宠后的打开方式和显示效果</p>
      </div>
    </header>

    <div v-if="isLoadingSettings" class="loading-state" role="status">
      <span class="spinner" aria-hidden="true"></span>
      <span>正在加载设置…</span>
    </div>
    <form v-else-if="form" @submit.prevent="save()">
      <section class="form-section" aria-labelledby="connection-title">
        <div class="section-heading">
          <div><h2 id="connection-title">问答入口</h2><p>单击桌宠时使用下面的浏览器和地址</p></div>
        </div>

        <div class="field">
          <label for="target-url">项目地址</label>
          <input id="target-url" v-model.trim="form.targetUrl" type="url" required spellcheck="false" placeholder="https://10.36.9.182:860" />
        </div>

        <div class="field">
          <label for="browser-type">打开方式</label>
          <select id="browser-type" v-model="form.browserType">
            <option value="system">系统默认浏览器</option>
            <option value="edge">Microsoft Edge</option>
            <option value="chrome">Google Chrome</option>
            <option value="firefox">Mozilla Firefox</option>
            <option value="custom">指定浏览器程序</option>
          </select>
        </div>

        <div v-if="form.browserType === 'custom'" class="field">
          <label for="browser-path">浏览器程序</label>
          <div class="path-row">
            <input id="browser-path" v-model="form.customBrowserPath" readonly placeholder="请选择本地 .exe 文件" />
            <button class="secondary compact" type="button" :disabled="isSaving" @click="chooseBrowser">选择文件</button>
          </div>
        </div>

        <div class="setting-toggle" :class="{ disabled: !isHttpTarget }">
          <div>
            <strong>允许 HTTP 内网地址</strong>
            <p v-if="isHttpTarget">{{ allowHttp ? `已允许 ${httpOrigin}` : '开启后即可访问当前 HTTP 地址' }}</p>
            <p v-else>当前地址使用 HTTPS，无需开启</p>
          </div>
          <label class="switch-control" aria-label="允许 HTTP 内网地址">
            <input type="checkbox" :checked="allowHttp" :disabled="!isHttpTarget" @change="toggleHttp" />
            <span aria-hidden="true"></span>
          </label>
        </div>
      </section>

      <section class="form-section" aria-labelledby="appearance-title">
        <div class="section-heading">
          <div><h2 id="appearance-title">显示方式</h2><p>调整桌宠所在层级和显示大小</p></div>
        </div>

        <div class="field-grid">
          <div class="field">
            <label for="window-mode">窗口模式</label>
            <select id="window-mode" v-model="form.windowMode">
              <option value="desktop">桌面模式</option>
              <option value="float">悬浮置顶</option>
            </select>
          </div>
          <div class="field">
            <label for="pet-scale">宠物大小</label>
            <select id="pet-scale" v-model.number="form.petScale">
              <option :value="0.8">80%</option><option :value="1">100%（默认）</option><option :value="1.2">120%</option><option :value="1.5">150%</option>
            </select>
          </div>
        </div>

        <div class="setting-toggle">
          <div>
            <strong>开机自动启动</strong>
            <p>登录 Windows 后自动运行桌宠，无需手动打开</p>
          </div>
          <label class="switch-control" aria-label="开机自动启动">
            <input v-model="form.autoStart" type="checkbox" />
            <span aria-hidden="true"></span>
          </label>
        </div>
      </section>

      <div class="feedback" aria-live="polite">
        <p v-if="error" class="error" role="alert">{{ error }}</p>
        <p v-else-if="notice" class="notice">{{ notice }}</p>
      </div>

      <div class="actions">
        <button class="primary" type="submit" :disabled="isSaving">{{ isSaving ? '正在保存…' : '保存设置' }}</button>
      </div>
    </form>
    <div v-else class="load-error" role="alert">
      <strong>设置加载失败</strong>
      <p>{{ error || '暂时无法读取桌宠设置。' }}</p>
      <button class="secondary" type="button" @click="refreshSettings">重新加载</button>
    </div>
  </main>
  <main v-else-if="isMenuWindow" class="pet-menu" aria-label="桌宠菜单">
    <div v-if="isLoadingSettings" class="menu-loading"><span class="spinner" aria-hidden="true"></span>正在读取状态…</div>
    <div v-else class="menu-list">
      <button class="menu-item" type="button" @click="runMenuAction('open')">
        <svg viewBox="0 0 24 24" aria-hidden="true"><path d="M5 12h14M13 6l6 6-6 6" /></svg>
        <span>打开问答系统</span>
      </button>

      <div class="menu-divider"></div>
      <p class="menu-section-label">动作选择</p>
      <button v-for="action in actionOptions" :key="action.value ?? 'auto'" class="menu-item action-item" :class="{ active: selectedAction === action.value }" type="button" :aria-pressed="selectedAction === action.value" @click="selectAction(action.value)">
        <svg viewBox="0 0 24 24" aria-hidden="true"><path d="m9 5 10 7-10 7Z" /></svg>
        <span>{{ action.label }}</span><i aria-hidden="true"></i>
      </button>
      <div class="menu-divider"></div>
      <button class="menu-item" :class="{ active: settings?.windowMode === 'desktop' }" type="button" @click="runMenuAction('desktop')">
        <svg viewBox="0 0 24 24" aria-hidden="true"><rect x="3" y="4" width="18" height="13" rx="2" /><path d="M8 21h8M12 17v4" /></svg>
        <span>桌面模式</span><i aria-hidden="true"></i>
      </button>
      <button class="menu-item" :class="{ active: settings?.windowMode === 'float' }" type="button" @click="runMenuAction('float')">
        <svg viewBox="0 0 24 24" aria-hidden="true"><path d="M7 3h10a2 2 0 0 1 2 2v10M5 7v12a2 2 0 0 0 2 2h12" /><path d="M10 14 21 3M15 3h6v6" /></svg>
        <span>悬浮置顶</span><i aria-hidden="true"></i>
      </button>

      <div class="menu-divider"></div>
      <button class="menu-item" type="button" @click="runMenuAction('settings')">
        <svg viewBox="0 0 24 24" aria-hidden="true"><circle cx="12" cy="12" r="3" /><path d="M19.4 15a1.7 1.7 0 0 0 .34 1.88l.06.06-2.83 2.83-.06-.06A1.7 1.7 0 0 0 15 19.4a1.7 1.7 0 0 0-1 .6 1.7 1.7 0 0 0-.4 1.1V21h-4v-.09A1.7 1.7 0 0 0 8.6 19.4a1.7 1.7 0 0 0-1.88.34l-.06.06-2.83-2.83.06-.06A1.7 1.7 0 0 0 4.6 15a1.7 1.7 0 0 0-.6-1 1.7 1.7 0 0 0-1.1-.4H3v-4h.09A1.7 1.7 0 0 0 4.6 8.6a1.7 1.7 0 0 0-.34-1.88l-.06-.06 2.83-2.83.06.06A1.7 1.7 0 0 0 9 4.6a1.7 1.7 0 0 0 1-.6 1.7 1.7 0 0 0 .4-1.1V3h4v.09A1.7 1.7 0 0 0 15.4 4.6a1.7 1.7 0 0 0 1.88-.34l.06-.06 2.83 2.83-.06.06A1.7 1.7 0 0 0 19.4 9c.15.37.36.7.6 1 .3.27.68.4 1.1.4h.09v4h-.09a1.7 1.7 0 0 0-1.7.6Z" /></svg>
        <span>桌宠设置</span>
      </button>
      <button class="menu-item" type="button" @click="runMenuAction('hide')">
        <svg viewBox="0 0 24 24" aria-hidden="true"><path d="M3 12s3.5-6 9-6 9 6 9 6-3.5 6-9 6-9-6-9-6Z" /><path d="m3 3 18 18" /></svg>
        <span>暂时隐藏</span>
      </button>
      <button class="menu-item danger" type="button" @click="runMenuAction('exit')">
        <svg viewBox="0 0 24 24" aria-hidden="true"><path d="M10 17l5-5-5-5M15 12H3M14 3h5a2 2 0 0 1 2 2v14a2 2 0 0 1-2 2h-5" /></svg>
        <span>退出桌宠</span>
      </button>
      <p v-if="error" class="menu-error" role="alert">{{ error }}</p>
    </div>
  </main>
  <main v-else class="pet-area" @mousemove="onMouseMove" @mouseup="onMouseUp" @mouseleave="start = null" @contextmenu="onContextMenu">
    <img ref="image" class="pet" :class="`state-${visualState}`" :src="petImage" :alt="petAlt" draggable="false" @mousedown="onMouseDown" />
    <div v-if="error" class="pet-error" role="alert">{{ error }}</div>
  </main>
</template>

<style scoped>
.pet-area { width: 100%; height: 100%; overflow: hidden; display: grid; place-items: center; background: transparent; }
.pet { width: 100%; height: 100%; object-fit: contain; cursor: pointer; user-select: none; filter: drop-shadow(0 5px 5px #18345455); }
.pet-error { position: absolute; left: 4px; right: 4px; bottom: 4px; padding: 3px; border-radius: 4px; font-size: 10px; color: #fff; background: #a92424dd; }
.settings { min-height: 100%; overflow: auto; padding: 24px 28px; color: #1d2e3b; background: #f4f6f8; }
.settings-header { margin-bottom: 18px; }
h1 { margin: 0; font-size: 21px; line-height: 1.25; letter-spacing: -.02em; }
.subtitle { margin: 4px 0 0; color: #667986; font-size: 11px; }
form { display: flex; flex-direction: column; gap: 12px; }
.form-section { padding: 17px 18px 18px; border: 1px solid #dce4e9; border-radius: 12px; background: #fff; box-shadow: 0 2px 8px #263b4b0a; }
.section-heading { margin-bottom: 15px; padding-bottom: 12px; border-bottom: 1px solid #edf1f4; }
h2 { margin: 0; font-size: 14px; line-height: 1.35; }
.section-heading p { margin: 3px 0 0; color: #71818c; font-size: 10px; }
.field { margin-top: 13px; }
.section-heading + .field, .section-heading + .field-grid { margin-top: 0; }
.field-grid { display: grid; grid-template-columns: 1fr 1fr; gap: 12px; }
label { display: block; margin-bottom: 6px; color: #344b5a; font-size: 11px; font-weight: 650; }
input:not([type='checkbox']), select { width: 100%; height: 40px; padding: 0 11px; border: 1px solid #cbd6dd; border-radius: 7px; color: #203746; background: #fff; transition: border-color .18s ease, box-shadow .18s ease; }
input:not([type='checkbox']):hover, select:hover { border-color: #9db2bf; }
input:not([type='checkbox']):focus, select:focus { border-color: #287cad; outline: none; box-shadow: 0 0 0 3px #287cad18; }
.path-row, .actions { display: flex; gap: 10px; }
.path-row input { min-width: 0; flex: 1; }
.setting-toggle { display: flex; align-items: center; justify-content: space-between; gap: 14px; margin-top: 15px; padding: 12px; border: 1px solid #dce5ea; border-radius: 8px; background: #f7fafb; }
.setting-toggle strong { display: block; color: #304957; font-size: 11px; }
.setting-toggle p { margin: 3px 0 0; color: #70818b; font-size: 9px; line-height: 1.45; }
.setting-toggle.disabled { opacity: .68; }
.switch-control { position: relative; flex: 0 0 36px; width: 36px; height: 20px; margin: 0; }
.switch-control input { position: absolute; width: 1px; height: 1px; opacity: 0; }
.switch-control span { position: absolute; inset: 0; border-radius: 999px; background: #b9c5cc; transition: background-color .18s ease; }
.switch-control span::after { position: absolute; top: 3px; left: 3px; width: 14px; height: 14px; border-radius: 50%; background: #fff; box-shadow: 0 1px 3px #20384633; transition: transform .18s ease; content: ''; }
.switch-control input:checked + span { background: #287cad; }
.switch-control input:checked + span::after { transform: translateX(16px); }
.switch-control input:focus-visible + span { outline: 2px solid #287cad; outline-offset: 2px; }
.switch-control input:disabled + span { cursor: not-allowed; }
button { height: 38px; padding: 0 16px; border: 1px solid transparent; border-radius: 7px; font-weight: 650; transition: color .18s ease, background-color .18s ease, border-color .18s ease, box-shadow .18s ease; }
button:disabled { cursor: not-allowed; opacity: .6; }
.secondary { color: #176a9c; border-color: #bfd7e6; background: #f5fbff; }
.secondary:not(:disabled):hover { border-color: #86b7d3; background: #e9f6fd; }
.compact { flex: 0 0 auto; padding: 0 12px; }
.primary { min-width: 102px; color: white; background: #126da9; box-shadow: 0 4px 10px #126da929; }
.primary:not(:disabled):hover { background: #0d5e94; box-shadow: 0 5px 13px #126da938; }
.actions { justify-content: flex-end; }
.feedback { min-height: 18px; padding: 0 2px; }
.notice, .error { margin: 0; font-size: 11px; line-height: 1.5; }
.notice { color: #657886; }.error { color: #b42318; }
.loading-state { display: flex; align-items: center; justify-content: center; gap: 9px; padding: 28px; border: 1px solid #dce4e9; border-radius: 12px; color: #657886; background: #fff; text-align: center; font-size: 12px; }
.spinner { width: 16px; height: 16px; border: 2px solid #c9dce8; border-top-color: #1677b8; border-radius: 50%; animation: spin .8s linear infinite; }
.load-error { padding: 24px; border: 1px solid #f0d2ce; border-radius: 12px; color: #6d302a; background: #fff9f8; text-align: center; }
.load-error strong { font-size: 14px; }.load-error p { margin: 6px 0 14px; font-size: 11px; line-height: 1.5; }
.pet-menu { width: 100%; height: 100%; margin: 0; overflow: hidden; border: 1px solid #d8e0e7; border-radius: 8px; color: #243746; background: #fff; }
.menu-list { height: 100%; padding: 6px; overflow: hidden; }.menu-loading { display: flex; height: 100%; align-items: center; justify-content: center; gap: 8px; color: #657886; font-size: 11px; }
.menu-item { display: grid; width: 100%; height: 40px; grid-template-columns: 22px 1fr 8px; align-items: center; gap: 9px; padding: 0 9px; border: 0; border-radius: 6px; color: #314858; background: transparent; text-align: left; font-size: 12px; font-weight: 600; }
.menu-item:hover, .menu-item:focus-visible { color: #105f8f; background: #eef6fb; }.menu-item svg { width: 17px; height: 17px; fill: none; stroke: currentColor; stroke-width: 1.7; stroke-linecap: round; stroke-linejoin: round; }
.menu-item i { display: none; width: 6px; height: 6px; border-radius: 50%; background: #167bb7; }.menu-item.active { color: #105f8f; background: #f3f8fb; }.menu-item.active i { display: block; }
.menu-item.danger { color: #9b3d37; }.menu-item.danger:hover, .menu-item.danger:focus-visible { color: #8c2f29; background: #fff3f2; }
.menu-divider { height: 1px; margin: 4px 8px; background: #e7edf1; }
.menu-section-label { margin: 5px 9px 3px; color: #657886; font-size: 11px; }
.menu-item.action-item { height: 30px; }
.menu-error { position: absolute; right: 8px; bottom: 8px; left: 8px; margin: 0; overflow: hidden; padding: 5px 7px; border-radius: 5px; color: #fff; background: #a33a34; font-size: 9px; text-overflow: ellipsis; white-space: nowrap; }
@keyframes spin { to { transform: rotate(360deg); } }
@media (prefers-reduced-motion: reduce) { .pet, .spinner { animation: none; } }
@media (max-width: 500px) { .settings { padding: 22px 18px; } .field-grid { grid-template-columns: 1fr; } .actions { flex-direction: column-reverse; } .actions button { width: 100%; } }
</style>
