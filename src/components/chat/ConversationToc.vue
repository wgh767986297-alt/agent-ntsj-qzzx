<template>
  <nav ref="tocRef" class="conversation-toc" aria-label="对话目录" @mouseleave="hoveredId = null">
    <div class="toc-lines" @focusout="handleFocusOut" @scroll="hoveredId = null">
      <button
        v-for="(msg, index) in messages"
        :key="msg.id"
        type="button"
        class="toc-line-item"
        :class="{ 'is-current': highlightedIndex === index }"
        :aria-label="getShortTitle(msg.content)"
        :aria-current="activeId === msg.id ? 'location' : undefined"
        @mouseenter="showPreview(msg.id, $event)"
        @focus="showPreview(msg.id, $event)"
        @click="handleItemClick(msg.id)"
      >
        <span class="toc-line" :style="{ width: `${getLineWidth(index)}px` }"></span>
      </button>
    </div>
    <Transition name="toc-fade">
      <div v-if="previewMessage" class="toc-question-bubble" :style="{ top: `${bubbleTop}px` }">
        {{ getShortTitle(previewMessage.content) }}
      </div>
    </Transition>
  </nav>
</template>

<script setup lang="ts">
import { computed, ref } from 'vue'
import type { Message } from '@/types/chat'

interface Props {
  messages: Message[]
  activeId: string | null
}

const props = defineProps<Props>()
const emit = defineEmits<{
  (e: 'scroll-to', id: string): void
}>()

const tocRef = ref<HTMLElement | null>(null)
const hoveredId = ref<string | null>(null)
const bubbleTop = ref(0)
const previewMessage = computed(() => props.messages.find((msg) => msg.id === hoveredId.value))
const highlightedIndex = computed(() => {
  const id = hoveredId.value || props.activeId
  return Math.max(0, props.messages.findIndex((msg) => msg.id === id))
})

const lineWidths = [26, 21, 17, 14, 11]
const getLineWidth = (index: number) =>
  lineWidths[Math.abs(index - highlightedIndex.value)] ?? 9

const getShortTitle = (content: string) => {
  const title = content.replace(/\s+/g, ' ').trim()
  return title.length > 60 ? title.slice(0, 60) + '...' : title
}

const showPreview = (id: string, event: Event) => {
  const item = event.currentTarget as HTMLElement
  const toc = tocRef.value
  if (!toc) return
  hoveredId.value = id
  const itemRect = item.getBoundingClientRect()
  bubbleTop.value = itemRect.top - toc.getBoundingClientRect().top + itemRect.height / 2
}

const handleFocusOut = (event: FocusEvent) => {
  if (!(event.currentTarget as HTMLElement).contains(event.relatedTarget as Node | null)) {
    hoveredId.value = null
  }
}

let lastClickTime = 0
const handleItemClick = (id: string) => {
  const now = Date.now()
  if (now - lastClickTime < 200) return
  lastClickTime = now
  emit('scroll-to', id)
}
</script>

<style scoped>
.conversation-toc {
  position: fixed;
  width: max-content;
  right: 30px;
  top: 50%;
  transform: translateY(-50%);
  z-index: 100;
}

.toc-lines {
  display: flex;
  flex-direction: column;
  width: 32px;
  max-height: calc(100vh - 64px);
  overflow-y: auto;
  scrollbar-width: none;
}

.toc-lines::-webkit-scrollbar {
  display: none;
}

.toc-line-item {
  display: flex;
  width: 32px;
  min-height: 18px;
  padding: 0;
  align-items: center;
  justify-content: flex-end;
  border: 0;
  background: transparent;
  cursor: pointer;
  transition: transform 180ms ease;
}

.toc-line-item:hover {
  transform: translateX(-2px);
}

.toc-line-item:focus-visible {
  outline: 2px solid var(--fg-accent, #3b82f6);
  outline-offset: 2px;
}

.toc-line {
  display: block;
  height: 2px;
  border-radius: 2px;
  background: var(--fg-text-muted, #94a3b8);
  opacity: 0.6;
  transition: width 180ms ease, background-color 180ms ease, opacity 180ms ease;
}

.toc-line-item.is-current .toc-line {
  height: 3px;
  background: var(--fg-accent, #3b82f6);
  opacity: 1;
}

.toc-question-bubble {
  position: absolute;
  right: calc(100% + 12px);
  width: max-content;
  max-width: min(320px, calc(100vw - 100px));
  padding: 9px 12px;
  border: 1px solid var(--fg-glass-border, rgba(0, 0, 0, 0.08));
  border-radius: 10px;
  background: var(--fg-glass-strong, #fff);
  color: var(--fg-text-main, #0f172a);
  box-shadow: var(--fg-glass-shadow, 0 4px 20px rgba(0, 0, 0, 0.12));
  font-size: 13px;
  line-height: 1.5;
  overflow-wrap: anywhere;
  pointer-events: none;
  transform: translate(5px, -50%);
  transition: opacity 150ms ease, transform 150ms ease;
}

.toc-question-bubble.toc-fade-enter-from,
.toc-question-bubble.toc-fade-leave-to {
  opacity: 0;
  transform: translate(5px, -50%);
}

.toc-question-bubble.toc-fade-enter-to,
.toc-question-bubble.toc-fade-leave-from {
  transform: translate(0, -50%);
}

@media (prefers-reduced-motion: reduce) {
  .toc-line,
  .toc-line-item,
  .toc-question-bubble {
    transition: none;
  }
}
</style>
