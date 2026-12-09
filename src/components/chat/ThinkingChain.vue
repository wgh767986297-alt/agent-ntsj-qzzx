<template>
  <section
    v-if="hasContent || isStreaming"
    ref="trace"
    class="thought-disclosure"
  >
    <button
      class="thought-disclosure__trigger"
      :class="{ 'is-thinking': isThinking }"
      type="button"
      :disabled="!hasContent"
      :aria-expanded="hasContent ? chainExpanded : undefined"
      @click="hasContent && toggleChain()"
    >
      <span class="thought-disclosure__mark" aria-hidden="true">
        <ThinkingOrb :active="isThinking" state="breathing" :size="20" icon-only />
      </span>
      <span class="thought-disclosure__label">{{ isThinking ? '正在思考…' : '思考过程' }}</span>
      <span v-if="!isThinking && elapsedLabel" class="agent-trace__timer" aria-hidden="true">{{ elapsedLabel }}</span>
      <span v-if="hasContent" class="trace-chevron" aria-hidden="true"></span>
    </button>

    <Transition
      name="trace-fold"
      @enter="expandFold"
      @leave="collapseFold"
      @after-enter="resetFold"
      @after-leave="resetFold"
      @enter-cancelled="resetFold"
      @leave-cancelled="resetFold"
    >
    <div
      v-if="hasContent"
      v-show="chainExpanded"
      class="agent-trace-fold"
      :inert="!chainExpanded"
      :aria-busy="isStreaming"
    >
      <div class="agent-trace-fold-inner">
        <ol class="agent-steps-rail">
          <li
            v-for="(step, index) in thinkingBlocks"
            :key="index"
            class="agent-step agent-step--text"
          >
            <ChatDotRound class="agent-step-icon" aria-hidden="true" />
            <div class="agent-step-body markdown-body" v-html="sanitizeAndRender(step.content)"></div>
          </li>

          <li
            v-for="step in toolSteps"
            :key="'tool-' + step.key"
            class="agent-step"
            :class="{ 'is-active': step.active }"
            :aria-current="step.active ? 'step' : undefined"
          >
            <details v-if="step.panels.length" class="agent-tool-panel">
              <summary class="agent-tool-summary">
                <Loading v-if="step.loading" class="agent-step-icon agent-step-loading" aria-hidden="true" />
                <svg v-else-if="step.icon === 'terminal'" class="agent-step-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><rect x="2.5" y="4" width="19" height="16" rx="2" /><path d="m6.5 9 3 3-3 3M12 15h5" /></svg>
                <Document v-else-if="step.icon === 'read'" class="agent-step-icon" aria-hidden="true" />
                <EditPen v-else-if="step.icon === 'patch'" class="agent-step-icon" aria-hidden="true" />
                <List v-else-if="step.icon === 'list'" class="agent-step-icon" aria-hidden="true" />
                <Tools v-else-if="step.icon === 'skill'" class="agent-step-icon" aria-hidden="true" />
                <Search v-else-if="step.icon === 'search'" class="agent-step-icon" aria-hidden="true" />
                <Setting v-else class="agent-step-icon" aria-hidden="true" />
                <span class="agent-tool-panel__name">{{ step.name || '工具调用' }}</span>
                <span v-if="step.loading" class="agent-tool-status">调用中</span>
                <span class="trace-chevron" aria-hidden="true"></span>
              </summary>
              <div class="agent-tool-details">
                <div v-for="panel in step.panels" :key="panel.kind" class="agent-tool-io">
                  <dl v-if="panel.fields.length" class="agent-tool-fields">
                    <div v-for="[key, value] in panel.fields" :key="key" class="agent-tool-field">
                      <dt>{{ key }}</dt>
                      <dd v-if="typeof value === 'string'" class="markdown-body" v-html="sanitizeAndRender(value)"></dd>
                      <dd v-else>{{ formatToolValue(value) }}</dd>
                    </div>
                  </dl>
                  <div v-else class="agent-tool-payload">
                    <div
                      v-if="typeof panel.value === 'string'"
                      class="agent-tool-text markdown-body"
                      v-html="sanitizeAndRender(panel.value)"
                    ></div>
                    <div v-else class="agent-tool-text">{{ formatToolValue(panel.value) }}</div>
                  </div>
                </div>
              </div>
            </details>
            <div v-else class="agent-tool-summary agent-tool-summary--empty" aria-disabled="true">
              <Loading v-if="step.loading" class="agent-step-icon agent-step-loading" aria-hidden="true" />
              <svg v-else-if="step.icon === 'terminal'" class="agent-step-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><rect x="2.5" y="4" width="19" height="16" rx="2" /><path d="m6.5 9 3 3-3 3M12 15h5" /></svg>
              <Document v-else-if="step.icon === 'read'" class="agent-step-icon" aria-hidden="true" />
              <EditPen v-else-if="step.icon === 'patch'" class="agent-step-icon" aria-hidden="true" />
              <List v-else-if="step.icon === 'list'" class="agent-step-icon" aria-hidden="true" />
              <Tools v-else-if="step.icon === 'skill'" class="agent-step-icon" aria-hidden="true" />
              <Search v-else-if="step.icon === 'search'" class="agent-step-icon" aria-hidden="true" />
              <Setting v-else class="agent-step-icon" aria-hidden="true" />
              <span class="agent-tool-panel__name">{{ step.name || '工具调用' }}</span>
              <span v-if="step.loading" class="agent-tool-status">调用中</span>
            </div>
          </li>

          <li
            v-if="bizContent"
            key="analysis"
            class="agent-step agent-step--text"
          >
            <DocumentChecked class="agent-step-icon" aria-hidden="true" />
            <div class="agent-step-body markdown-body" v-html="sanitizeAndRender(bizContent)"></div>
          </li>
        </ol>
      </div>
    </div>
    </Transition>
  </section>
</template>

<script setup lang="ts">
import { computed, onBeforeUnmount, ref, watch } from 'vue'
import { ChatDotRound, Document, DocumentChecked, EditPen, List, Loading, Search, Setting, Tools } from '@element-plus/icons-vue'
import ThinkingOrb from './ThinkingOrb.vue'
import type { ProcessTextBlock, ThinkingBlock, ToolCallGroup } from '@/types/chat'

interface Props {
  thinkingBlocks: ThinkingBlock[]
  toolCallGroups: ToolCallGroup[]
  processTextBlocks: ProcessTextBlock[]
  isStreaming: boolean
  isThinking: boolean
  startedAt?: number
  sanitizeAndRender: (content: string) => string
}

const props = defineProps<Props>()
const trace = ref<HTMLElement | null>(null)
const chainExpanded = ref(props.isStreaming)
const userToggled = ref(false)
const elapsedMs = ref(0)
let timerStart = 0
let timerHandle: number | null = null
let collapseTimer: number | undefined

const expandFold = (element: Element) => {
  const fold = element as HTMLElement
  fold.style.maxHeight = '0px'
  void fold.offsetHeight
  fold.style.maxHeight = `${fold.scrollHeight}px`
}

const collapseFold = (element: Element) => {
  const fold = element as HTMLElement
  fold.style.maxHeight = `${fold.offsetHeight}px`
  void fold.offsetHeight
  fold.style.maxHeight = '0px'
}

const resetFold = (element: Element) => {
  (element as HTMLElement).style.removeProperty('max-height')
}

const bizContent = computed(() => props.processTextBlocks.map((block) => block.content).join(''))
const toolSteps = computed(() =>
  props.toolCallGroups.map(({ toolCall, toolResult }, index) => {
    const name = toolCall.toolName || ''
    const loading = props.isStreaming && !toolResult
    const resultPanel = toolResult?.content ? toolPanel(toolResult.content) : null
    return {
      key: index,
      name,
      icon: name.includes('code_run') ? 'terminal'
        : name.includes('file_rea') ? 'read'
        : name.includes('file_patch') || name.includes('file_write') ? 'patch'
        : name.includes('skill_list') ? 'list'
        : name.includes('skill_run') ? 'skill'
        : name.includes('search') ? 'search' : 'default',
      panels: resultPanel?.hasContent ? [resultPanel] : [],
      loading,
      active: loading || (props.isThinking && !bizContent.value && !toolResult && index === props.toolCallGroups.length - 1),
    }
  }),
)
const hasContent = computed(
  () => props.thinkingBlocks.length > 0 || toolSteps.value.length > 0 || Boolean(bizContent.value),
)
const elapsedLabel = computed(() => {
  if (elapsedMs.value <= 0 && !props.isStreaming) return ''
  return `${(elapsedMs.value / 1000).toFixed(1)}s`
})

function toggleChain() {
  userToggled.value = true
  window.clearTimeout(collapseTimer)
  chainExpanded.value = !chainExpanded.value
}

function toolPanel(payload: unknown) {
  let value = payload
  if (typeof payload === 'string') {
    const text = unwrapToolFence(payload)
    value = text
    if (text.startsWith('{') || text.startsWith('[')) {
      try {
        value = JSON.parse(text)
      } catch {
        // 流式 JSON 未收全时先按原文显示。
      }
    }
  }
  const fields = value !== null && typeof value === 'object' && !Array.isArray(value)
    ? Object.entries(value as Record<string, unknown>)
    : []
  const hasContent = fields.length > 0 || (typeof value === 'string' ? Boolean(value.trim()) : value != null)
  return { kind: 'result', value, fields, hasContent }
}

function unwrapToolFence(content: string): string {
  let text = content.trim()
  text = text.replace(/^```[^\r\n]*\r?\n/, '').replace(/\r?\n?```\s*$/, '')
  return text.replace(/(?:\r?\n)[ \t]*(?:[·•][ \t]*)?`{1,3}[ \t]*$/, '').trimEnd()
}

function formatToolValue(value: unknown): string {
  if (typeof value === 'string') return value
  try {
    const isFlatList = Array.isArray(value) && value.every((item) => item === null || typeof item !== 'object')
    return JSON.stringify(value, null, isFlatList ? undefined : 2) ?? String(value)
  } catch {
    return String(value)
  }
}

function stopTimer() {
  if (timerHandle !== null) {
    window.clearInterval(timerHandle)
    timerHandle = null
  }
}

function updateElapsed() {
  elapsedMs.value = Math.max(0, Date.now() - timerStart)
}

watch(
  () => props.isStreaming,
  (streaming, wasStreaming) => {
    window.clearTimeout(collapseTimer)
    if (streaming) {
      timerStart = props.startedAt || Date.now()
      updateElapsed()
      timerHandle = window.setInterval(updateElapsed, 100)
      if (!userToggled.value) chainExpanded.value = true
    } else {
      if (timerHandle !== null) updateElapsed()
      stopTimer()
      if (wasStreaming && !userToggled.value) {
        collapseTimer = window.setTimeout(() => {
          if (!trace.value?.contains(document.activeElement)) chainExpanded.value = false
        }, 1000)
      }
    }
  },
  { immediate: true },
)

onBeforeUnmount(() => {
  stopTimer()
  window.clearTimeout(collapseTimer)
})
</script>

<style scoped>
.thought-disclosure {
  margin-bottom: 12px;
  margin-left: -8px;
  color: var(--fg-text-sub, #334155);
}

.thought-disclosure__trigger {
  display: flex;
  width: max-content;
  max-width: 100%;
  min-height: 32px;
  align-items: center;
  gap: 8px;
  padding: 3px 6px 3px 0;
  border: 0;
  border-radius: 5px;
  background: transparent;
  color: var(--fg-text-muted, #64748b);
  font: inherit;
  font-size: 13px;
  text-align: left;
}

button.thought-disclosure__trigger,
.agent-tool-summary {
  cursor: pointer;
}

.agent-tool-summary--empty {
  cursor: default;
  color: var(--fg-text-muted, #64748b);
}

button.thought-disclosure__trigger:disabled {
  cursor: default;
}

button.thought-disclosure__trigger:hover,
.agent-tool-summary:hover {
  color: var(--fg-text-main, #0f172a);
}

button.thought-disclosure__trigger:focus-visible,
.agent-tool-summary:focus-visible {
  outline: 2px solid var(--fg-accent, #2563eb);
  outline-offset: 2px;
}

.thought-disclosure__label {
  font-weight: 600;
  white-space: nowrap;
}

.thought-disclosure__trigger.is-thinking {
  min-height: var(--assistant-avatar-size, 32px);
}

.thought-disclosure__trigger.is-thinking .thought-disclosure__label {
  color: var(--fg-text-sub, #334155);
}

@supports ((background-clip: text) or (-webkit-background-clip: text)) {
  .thought-disclosure__trigger.is-thinking .thought-disclosure__label {
    background-image: linear-gradient(105deg, currentColor 33%, var(--fg-accent, #2563eb) 50%, currentColor 67%);
    background-size: 250% 100%;
    -webkit-background-clip: text;
    background-clip: text;
    -webkit-text-fill-color: transparent;
    animation: thought-label-shimmer 2.4s linear infinite;
  }
}

@keyframes thought-label-shimmer {
  from { background-position: 100% 0; }
  to { background-position: 0 0; }
}

.thought-disclosure__mark {
  width: 20px;
  height: 20px;
  flex-shrink: 0;
  display: grid;
  place-items: center;
}

.agent-trace__timer {
  font-size: 12px;
  font-variant-numeric: tabular-nums;
  white-space: nowrap;
}

.trace-chevron {
  width: 6px;
  height: 6px;
  flex-shrink: 0;
  margin-inline: 2px;
  border-right: 1.5px solid currentColor;
  border-bottom: 1.5px solid currentColor;
  color: var(--fg-text-muted, #64748b);
  transform: rotate(-45deg);
  transition: transform 170ms ease;
}

[aria-expanded='true'] > .trace-chevron,
.agent-tool-panel[open] > summary > .trace-chevron {
  transform: translateY(-2px) rotate(45deg);
}

.trace-fold-enter-active,
.trace-fold-leave-active {
  overflow: hidden;
  transition: max-height 260ms ease, opacity 180ms ease;
}

.trace-fold-enter-from,
.trace-fold-leave-to {
  opacity: 0;
}

.agent-trace-fold-inner {
  min-height: 0;
  overflow: hidden;
}

.agent-steps-rail {
  display: grid;
  gap: 12px;
  margin: 0;
  padding: 5px 0 8px;
  list-style: none;
}

.agent-step {
  min-width: 0;
}

.agent-step--text {
  display: grid;
  grid-template-columns: 15px minmax(0, 1fr);
  gap: 8px;
}

.agent-step-icon {
  width: 15px;
  height: 15px;
  flex-shrink: 0;
  color: var(--fg-text-muted, #64748b);
}

.agent-step--text > .agent-step-icon {
  margin-top: 3px;
}

.agent-step.is-active .agent-step-icon {
  color: var(--fg-accent, #2563eb);
}

.agent-step-loading {
  animation: tool-loading-spin 1s linear infinite;
}

@keyframes tool-loading-spin {
  to { transform: rotate(360deg); }
}

.agent-step-body {
  font-size: 13px;
  line-height: 1.7;
  overflow-wrap: anywhere;
}

.agent-step-body :deep(p) {
  margin-block: 0 6px;
}

.thought-disclosure :deep(img.emoji-image) {
  display: inline-block;
  width: 1em;
  height: 1em;
  margin: 0;
  object-fit: contain;
  vertical-align: -0.12em;
}

.agent-tool-summary {
  display: flex;
  width: fit-content;
  max-width: 100%;
  min-height: 22px;
  align-items: center;
  gap: 8px;
  border-radius: 4px;
  font-size: 13px;
  font-weight: 550;
  line-height: 1.45;
  list-style: none;
}

.agent-tool-summary::-webkit-details-marker {
  display: none;
}

.agent-tool-panel__name {
  overflow-wrap: anywhere;
}

.agent-tool-status {
  color: var(--fg-text-muted, #64748b);
  font-size: 11px;
  font-weight: 400;
  white-space: nowrap;
}

@supports ((background-clip: text) or (-webkit-background-clip: text)) {
  .agent-step.is-active .agent-tool-panel__name {
    background-image: linear-gradient(105deg, currentColor 33%, var(--fg-accent, #2563eb) 50%, currentColor 67%);
    background-size: 250% 100%;
    -webkit-background-clip: text;
    background-clip: text;
    -webkit-text-fill-color: transparent;
    animation: tool-title-sweep 1.8s ease-in-out infinite;
  }
}

@keyframes tool-title-sweep {
  from { background-position: 100% 0; }
  to { background-position: 0 0; }
}

.agent-tool-details {
  display: grid;
  gap: 12px;
  max-width: 620px;
  margin-top: 8px;
  margin-inline-start: 23px;
}

.agent-tool-fields,
.agent-tool-payload {
  margin: 0;
  border: 1px solid var(--app-border, #dbe3ef);
  border-radius: 8px;
  background: var(--app-panel-muted, #eef2f8);
}

.agent-tool-field {
  display: grid;
  grid-template-columns: minmax(72px, 1fr) minmax(0, 2fr);
  gap: 12px;
  align-items: baseline;
  padding: 6px 10px;
  font-size: 13px;
  overflow-wrap: anywhere;
}

.agent-tool-field + .agent-tool-field {
  border-top: 1px solid var(--app-border, #dbe3ef);
}

.agent-tool-field dt {
  color: var(--fg-text-muted, #64748b);
  font-size: 12px;
}

.agent-tool-field dd,
.agent-tool-text {
  min-width: 0;
  margin: 0;
  line-height: 1.55;
  white-space: pre-wrap;
  overflow-wrap: anywhere;
}

.agent-tool-payload {
  min-width: 0;
  padding: 8px 10px;
}

.agent-tool-payload .agent-tool-text {
  font-size: 12px;
}

.agent-tool-text :deep(p),
.agent-tool-field dd :deep(p) {
  margin: 0;
}

@media (prefers-reduced-motion: reduce) {
  .thought-disclosure__trigger.is-thinking .thought-disclosure__label {
    animation: none;
  }

  .thought-disclosure__trigger.is-thinking .thought-disclosure__label {
    background-image: none;
    -webkit-text-fill-color: currentColor;
  }

  .agent-step.is-active .agent-tool-panel__name {
    background-image: none;
    -webkit-text-fill-color: currentColor;
    animation: none;
  }

  .agent-step-loading {
    animation: none;
  }

  .trace-fold-enter-active,
  .trace-fold-leave-active,
  .trace-chevron {
    transition: none;
  }
}
</style>
