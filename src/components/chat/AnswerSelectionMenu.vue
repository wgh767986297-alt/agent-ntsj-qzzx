<template>
  <Teleport to="body">
    <div
      v-if="selection"
      ref="menu"
      class="answer-selection-menu"
      role="group"
      aria-label="选中文本操作"
      :style="position ? { left: `${position.left}px`, top: `${position.top}px` } : { visibility: 'hidden' }"
      @mousedown.prevent
      @focusout="handleFocusOut"
    >
      <button type="button" @click="choose('quote')"><ChatLineRound aria-hidden="true" />引用</button>
      <button type="button" @click="choose('read')"><Headset aria-hidden="true" />朗读</button>
      <button type="button" @click="choose('copy')"><CopyDocument aria-hidden="true" />复制</button>
    </div>
  </Teleport>
</template>

<script setup lang="ts">
import { nextTick, onBeforeUnmount, onMounted, ref } from 'vue'
import { ChatLineRound, CopyDocument, Headset } from '@element-plus/icons-vue'

type Action = 'quote' | 'read' | 'copy'
type SelectedText = { text: string; messageId: string }

const props = defineProps<{ container: HTMLElement | null }>()
const emit = defineEmits<{ action: [action: Action, selection: SelectedText] }>()
const menu = ref<HTMLElement | null>(null)
const selection = ref<SelectedText | null>(null)
const position = ref<{ left: number; top: number } | null>(null)
let frame = 0

function hideMenu() {
  selection.value = null
  position.value = null
}

function clearSelection() {
  hideMenu()
  window.getSelection()?.removeAllRanges()
}

function choose(action: Action) {
  const selected = selection.value
  if (!selected) return
  clearSelection()
  emit('action', action, selected)
}

async function updateMenu() {
  const nativeSelection = window.getSelection()
  if (!nativeSelection?.rangeCount || nativeSelection.isCollapsed) {
    if (!menu.value?.contains(document.activeElement)) hideMenu()
    return
  }

  const range = nativeSelection.getRangeAt(0)
  const common = range.commonAncestorContainer
  const answer = (common instanceof Element ? common : common.parentElement)?.closest('[data-tts-text]')
  const messageId = answer?.closest<HTMLElement>('.ai-message')?.dataset.messageId
  const text = nativeSelection.toString().trim()
  if (!answer || !messageId || !text || !props.container?.contains(answer)) {
    hideMenu()
    return
  }

  selection.value = { text, messageId }
  await nextTick()
  if (!menu.value || !answer.isConnected) return

  const rect = range.getBoundingClientRect()
  const clip = answer.closest('.el-scrollbar__wrap')?.getBoundingClientRect()
  const left = Math.max(0, clip?.left ?? 0, rect.left)
  const right = Math.min(window.innerWidth, clip?.right ?? window.innerWidth, rect.right)
  const top = Math.max(0, clip?.top ?? 0, rect.top)
  const bottom = Math.min(window.innerHeight, clip?.bottom ?? window.innerHeight, rect.bottom)
  if (left >= right || top >= bottom) {
    hideMenu()
    return
  }

  const { width, height } = menu.value.getBoundingClientRect()
  const gap = 8
  const above = top - height - gap
  const below = bottom + gap
  const preferBelow = window.matchMedia('(pointer: coarse)').matches
  position.value = {
    left: Math.max(gap, Math.min((left + right - width) / 2, window.innerWidth - width - gap)),
    top: (preferBelow || above < gap) && below + height <= window.innerHeight - gap
      ? below
      : Math.max(gap, above),
  }
}

function scheduleUpdate() {
  if (frame) return
  frame = window.requestAnimationFrame(() => {
    frame = 0
    void updateMenu()
  })
}

function handlePointerDown(event: PointerEvent) {
  if (event.target instanceof Node && !menu.value?.contains(event.target)) hideMenu()
}

function handleFocusOut(event: FocusEvent) {
  if (selection.value && !(event.relatedTarget instanceof Node && menu.value?.contains(event.relatedTarget))) {
    clearSelection()
  }
}

function handleKeyDown(event: KeyboardEvent) {
  if (!selection.value || !menu.value) return
  if (event.key === 'Escape') {
    event.preventDefault()
    clearSelection()
  } else if (
    event.key === 'Tab' &&
    !event.shiftKey &&
    !menu.value.contains(document.activeElement) &&
    (document.activeElement === document.body || props.container?.contains(document.activeElement))
  ) {
    event.preventDefault()
    menu.value.querySelector('button')?.focus()
  }
}

onMounted(() => {
  document.addEventListener('selectionchange', scheduleUpdate)
  document.addEventListener('pointerdown', handlePointerDown)
  document.addEventListener('keydown', handleKeyDown)
  window.addEventListener('scroll', scheduleUpdate, true)
  window.addEventListener('resize', scheduleUpdate)
})

onBeforeUnmount(() => {
  document.removeEventListener('selectionchange', scheduleUpdate)
  document.removeEventListener('pointerdown', handlePointerDown)
  document.removeEventListener('keydown', handleKeyDown)
  window.removeEventListener('scroll', scheduleUpdate, true)
  window.removeEventListener('resize', scheduleUpdate)
  window.cancelAnimationFrame(frame)
})
</script>

<style scoped>
.answer-selection-menu {
  position: fixed;
  z-index: 60;
  display: flex;
  gap: 2px;
  padding: 4px;
  border: 1px solid var(--fg-popover-border);
  border-radius: 10px;
  background: var(--fg-popover-bg);
  box-shadow: var(--fg-glass-shadow);
  backdrop-filter: blur(16px);
  user-select: none;
}

.answer-selection-menu button {
  display: inline-flex;
  min-height: 34px;
  align-items: center;
  gap: 5px;
  padding: 0 9px;
  border: 0;
  border-radius: 6px;
  background: transparent;
  color: var(--fg-text-sub);
  font: inherit;
  font-size: 13px;
  white-space: nowrap;
  cursor: pointer;
}

.answer-selection-menu button:hover,
.answer-selection-menu button:focus-visible {
  background: var(--fg-accent-soft);
  color: var(--fg-accent);
}

.answer-selection-menu button:focus-visible {
  outline: 2px solid var(--fg-accent);
  outline-offset: -2px;
}

.answer-selection-menu svg {
  width: 15px;
  height: 15px;
}

@media (pointer: coarse) {
  .answer-selection-menu button {
    min-height: 44px;
  }
}
</style>
