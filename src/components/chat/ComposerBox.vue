<template>
  <div
    ref="hostRef"
    class="border-beam-host composer-card"
    :class="[
      variant === 'hero' ? 'is-hero' : 'is-dock',
      {
        'is-focused': isFocused,
        'is-active': isStreaming || isTyping,
        'is-shake': isShaking,
        'is-recording': isRecording,
      },
    ]"
    data-beam-size="pulse-inner"
    data-beam-variant="colorful"
    :data-beam-active="isStreaming || isTyping ? 'true' : undefined"
    @mousemove="handlePointerMove"
    @mouseleave="handlePointerLeave"
  >
    <!-- 悬停背景发光层（hover 保留光晕；问答流式期间切换为内蕴呼吸 + 幻彩） -->
    <div class="composer-pointer-glow" aria-hidden="true"></div>
    <div class="border-beam-bloom" aria-hidden="true"></div>
    <div class="border-beam-ring" aria-hidden="true"></div>
    <div class="composer-focus-rib" aria-hidden="true"></div>

    <!-- @技能智能匹配浮层 -->
    <Transition name="skill-pop">
      <div
        v-if="skillSuggestVisible"
        class="skill-mention-panel"
        role="listbox"
        aria-label="选择技能"
      >
        <div class="genie-menu-content">
          <div
            v-if="skillSuggestions.length > 0"
            ref="skillListRef"
            class="skill-mention-panel__list"
          >
            <button
              v-for="skill in skillSuggestions"
              :key="skill.name"
              type="button"
              role="option"
              :aria-selected="selectedSkillNames.has(skill.name)"
              class="skill-mention-item"
              :class="{ 'is-selected': selectedSkillNames.has(skill.name) }"
              @mousedown.prevent="emit('selectSkill', skill)"
            >
              <span class="skill-mention-item__left">
                <span class="skill-mention-item__at" aria-hidden="true">@</span>
                <span class="skill-mention-item__name">{{ skill.name }}</span>
                <el-icon
                  v-if="selectedSkillNames.has(skill.name)"
                  class="skill-mention-item__check"
                  aria-label="已选择"
                >
                  <Check />
                </el-icon>
              </span>
              <span
                v-if="skill.description || skill.category"
                class="skill-mention-item__right"
              >
                <el-tooltip
                  v-if="skill.description"
                  :content="skill.description"
                  placement="top"
                  :show-after="250"
                  popper-class="symboolic-el-tooltip skill-mention-description-tooltip"
                  transition="symboolic-tooltip"
                >
                  <span class="skill-mention-item__desc">{{ skill.description }}</span>
                </el-tooltip>
                <span v-if="skill.category" class="skill-mention-item__cat">
                  {{ skill.category }}
                </span>
              </span>
            </button>
          </div>
          <div v-else-if="skillSuggestLoading" class="skill-mention-panel__empty">
            正在检索技能...
          </div>
          <div v-else class="skill-mention-panel__empty">未找到匹配的技能</div>
        </div>
      </div>
    </Transition>

    <div class="composer-surface">
      <!-- Strata 内蕴呼吸幻彩洗光层（pulse-inner，位于玻璃卡片内部、内容下方） -->
      <div class="border-beam-inner-pulse" aria-hidden="true"></div>
      <!-- 顶部已选附件 / 技能 / 知识库标签条 -->
      <div
        v-if="uploadedFiles.length > 0 || selectedSkills.length > 0 || selectedWarehouse"
        class="composer-chips-bar"
      >
        <div v-if="selectedWarehouse" class="composer-chip is-warehouse">
          <el-icon><Collection /></el-icon>
          <span class="composer-chip__label">{{ selectedWarehouse.warehouse_name }}</span>
          <button
            type="button"
            class="composer-chip__close symboolic-action"
            aria-label="取消知识库"
            @click="emit('selectWarehouse', null)"
          >
            <el-icon><Close /></el-icon>
            <span class="symboolic-tip">取消关联知识库</span>
          </button>
        </div>

        <div v-for="skill in selectedSkills" :key="skill.name" class="composer-chip is-skill">
          <span class="composer-chip__at">@</span>
          <el-tooltip
            :content="skill.description || '暂无技能描述'"
            placement="top"
            :show-after="250"
            popper-class="symboolic-el-tooltip"
            transition="symboolic-tooltip"
          >
            <span class="composer-chip__label">{{ skill.name }}</span>
          </el-tooltip>
          <button
            type="button"
            class="composer-chip__close symboolic-action"
            aria-label="移除技能"
            @click="emit('removeSkill', skill.name)"
          >
            <el-icon><Close /></el-icon>
            <span class="symboolic-tip">移除技能</span>
          </button>
        </div>

        <div
          v-for="file in uploadedFiles"
          :key="file.filename"
          class="composer-chip is-file"
          :class="{
            'is-error': file.status === 'error',
            'is-uploading': file.status === 'uploading',
          }"
        >
          <img :src="getFileIcon(file.filename)" alt="" class="composer-chip__file-icon" />
          <span class="composer-chip__label">{{ file.filename }}</span>
          <span v-if="file.status === 'uploading'" class="composer-chip__status">
            <el-icon class="is-loading"><Loading /></el-icon>
          </span>
          <button
            v-else-if="file.status === 'error'"
            type="button"
            class="composer-chip__retry symboolic-action"
            aria-label="重新上传"
            @click="emit('retryFile', file.filename)"
          >
            <el-icon><RefreshRight /></el-icon>
            <span class="symboolic-tip">重新上传</span>
          </button>
          <button
            type="button"
            class="composer-chip__close symboolic-action"
            aria-label="移除附件"
            @click="emit('removeFile', file.filename)"
          >
            <el-icon><Close /></el-icon>
            <span class="symboolic-tip">移除附件</span>
          </button>
        </div>
      </div>

      <ul v-if="quotedTexts.length" class="composer-quotes" aria-label="引用片段">
        <li v-for="(quote, index) in quotedTexts" :key="index" class="composer-quote">
          <ChatLineRound class="composer-quote__icon" aria-hidden="true" />
          <blockquote class="composer-quote__text" :title="quote">{{ quote }}</blockquote>
          <button
            type="button"
            class="composer-quote__remove"
            :aria-label="`移除引用 ${index + 1}`"
            @click="emit('removeQuote', index)"
          >
            <Close aria-hidden="true" />
          </button>
        </li>
      </ul>

      <!-- 文本输入区域 + 欢迎态打字机占位 -->
      <div class="composer-input-wrap">
        <div v-if="showTypewriterOverlay" class="symboolic-typewriter" aria-hidden="true">
          <span>{{ typedPlaceholder }}</span>
          <span class="symboolic-typewriter__cursor"></span>
        </div>

        <textarea
          ref="textareaRef"
          :value="modelValue"
          :rows="variant === 'hero' ? 2 : 1"
          :placeholder="showTypewriterOverlay ? '' : fallbackPlaceholder"
          class="composer-textarea"
          :class="{ 'is-hero': variant === 'hero' }"
          @input="handleInput"
          @focus="handleFocus"
          @blur="handleBlur"
          @keydown="handleKeyDown"
          @paste="emit('paste', $event)"
          @compositionstart="isComposing = true"
          @compositionend="isComposing = false"
        ></textarea>
      </div>

      <!-- 底部操作工具栏 -->
      <div class="composer-toolbar">
        <div class="composer-toolbar__left">
          <!-- 知识库选择器 -->
          <el-popover
            v-model:visible="warehousePopoverVisible"
            placement="top-start"
            :width="272"
            trigger="click"
            transition="genie-menu"
            :show-arrow="false"
            popper-class="composer-glass-popover genie-popper genie-dir-top"
            @before-enter="onPopoverBeforeEnter('warehouse', warehouseMenuRef)"
            @before-leave="onPopoverBeforeLeave('warehouse')"
          >
            <template #reference>
              <button
                type="button"
                class="composer-tool-btn symboolic-action tip-left"
                :class="{ 'is-active': !!selectedWarehouse }"
                aria-label="选择知识库"
              >
                <el-icon><Collection /></el-icon>
                <span class="composer-tool-btn__text">
                  {{ selectedWarehouse ? selectedWarehouse.warehouse_name : '知识库' }}
                </span>
                <span class="symboolic-tip">关联警务知识库检索</span>
              </button>
            </template>

            <div class="genie-menu-surface">
              <div ref="warehouseMenuRef" class="genie-menu-content composer-pop-menu">
                <div class="composer-pop-menu__title">选择检索知识库</div>
                <button
                  type="button"
                  class="composer-pop-option"
                  :class="{ 'is-selected': !selectedWarehouse }"
                  @click="handleChooseWarehouse(null)"
                >
                  <span>不限定知识库（全库通用）</span>
                  <el-icon v-if="!selectedWarehouse"><Check /></el-icon>
                </button>
                <button
                  v-for="wh in warehouses"
                  :key="wh.warehouse_id"
                  type="button"
                  class="composer-pop-option"
                  :class="{ 'is-selected': selectedWarehouse?.warehouse_id === wh.warehouse_id }"
                  @click="handleChooseWarehouse(wh)"
                >
                  <span>{{ wh.warehouse_name }}</span>
                  <el-icon v-if="selectedWarehouse?.warehouse_id === wh.warehouse_id"
                    ><Check
                  /></el-icon>
                </button>
                <div v-if="!warehouses.length" class="composer-pop-empty">暂无可用知识库</div>
              </div>
            </div>
          </el-popover>

          <!-- @ 技能 -->
          <button
            type="button"
            class="composer-tool-btn symboolic-action"
            :class="{ 'is-active': selectedSkills.length > 0 }"
            aria-label="选择技能"
            @click="emit('openSkillPicker')"
          >
            <span class="composer-tool-at">@</span>
            <span class="composer-tool-btn__text">技能</span>
            <span class="symboolic-tip">调用 @ 警务智能技能</span>
          </button>

          <!-- 上传附件 -->
          <button
            type="button"
            class="composer-tool-btn symboolic-action"
            aria-label="上传附件"
            @click="emit('uploadClick')"
          >
            <el-icon><Paperclip /></el-icon>
            <span class="composer-tool-btn__text">附件</span>
            <span class="symboolic-tip">上传案情材料、文档或截图</span>
          </button>
        </div>

        <div class="composer-toolbar__right">
          <!-- 模型选择器 -->
          <el-popover
            v-model:visible="modelPopoverVisible"
            role="dialog"
            placement="top-end"
            :width="254"
            trigger="click"
            transition="genie-menu"
            :show-arrow="false"
            popper-class="composer-glass-popover genie-popper genie-dir-top"
            @before-enter="onPopoverBeforeEnter('model', modelMenuRef)"
            @before-leave="onPopoverBeforeLeave('model')"
          >
            <template #reference>
              <button
                ref="modelTriggerRef"
                type="button"
                class="model-picker-trigger symboolic-action"
                :class="{ 'is-open': modelPopoverVisible }"
                :data-tooltip-suspended="modelPopoverVisible ? '' : undefined"
                aria-label="切换推理模型"
              >
                <el-icon class="model-picker-icon" aria-hidden="true"><Operation /></el-icon>
                <span class="model-picker-label">{{ selectedModelLabel }}</span>
                <el-icon class="model-picker-arrow" aria-hidden="true"><ArrowDown /></el-icon>
                <span class="symboolic-tip">{{ selectedModelLabel }}</span>
              </button>
            </template>

            <div class="genie-menu-surface">
              <div ref="modelMenuRef" class="genie-menu-content composer-pop-menu">
                <div class="composer-pop-menu__title">选择回答模型</div>
                <div v-if="modelListLoading" class="composer-pop-empty">加载模型中...</div>
                <button
                  v-for="model in modelList"
                  :key="model.name"
                  type="button"
                  class="composer-pop-option"
                  :class="{ 'is-selected': selectedModelLabel === model.name }"
                  @click="handleChooseModel(model.name)"
                >
                  <span>{{ model.name }}</span>
                  <el-icon v-if="selectedModelLabel === model.name"><Check /></el-icon>
                </button>
                <div v-if="!modelListLoading && !modelList.length" class="composer-pop-empty">
                  暂无可用模型
                </div>
              </div>
            </div>
          </el-popover>

          <!-- 实时语音转写 -->
          <button
            type="button"
            class="composer-mic-btn symboolic-action"
            :class="{
              'is-recording': isRecording,
              'is-connecting': isTranscriptionConnecting,
            }"
            :disabled="isTranscriptionConnecting || isStreaming"
            :aria-label="isRecording ? '停止录音' : '开始语音输入'"
            @click="emit('toggleVoice')"
          >
            <el-icon v-if="isTranscriptionConnecting" class="is-loading"><Loading /></el-icon>
            <span v-else-if="isRecording" class="mic-stop-square"></span>
            <el-icon v-else><Microphone /></el-icon>
            <span class="symboolic-tip">
              {{
                isRecording
                  ? '点击停止语音转写'
                  : isTranscriptionConnecting
                    ? '正在连接语音...'
                    : '实时语音转写输入'
              }}
            </span>
          </button>

          <!-- 发送 / 停止主按钮 -->
          <button
            v-if="isStreaming || isTyping || showStopIcon"
            type="button"
            class="composer-send-btn is-stop symboolic-action tip-right"
            aria-label="停止生成"
            @click="emit('stop')"
          >
            <span class="stop-square-glyph"></span>
            <span class="symboolic-tip">停止当前生成</span>
          </button>

          <button
            v-else
            type="button"
            class="composer-send-btn symboolic-action tip-right"
            :class="{ 'is-ready': hasSendableContent }"
            aria-label="发送消息"
            @click="handleSendClick"
          >
            <svg
              viewBox="0 0 24 24"
              width="17"
              height="17"
              fill="none"
              stroke="currentColor"
              stroke-width="2.3"
            >
              <path d="M12 19V5M5 12l7-7 7 7" stroke-linecap="round" stroke-linejoin="round" />
            </svg>
            <span class="symboolic-tip">发送消息 (Enter)</span>
          </button>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed, nextTick, onBeforeUnmount, onMounted, ref, watch } from 'vue'
import { ElIcon, ElPopover, ElTooltip } from 'element-plus'
import {
  ArrowDown,
  ChatLineRound,
  Check,
  Close,
  Collection,
  Loading,
  Operation,
  Microphone,
  Paperclip,
  RefreshRight,
} from '@element-plus/icons-vue'
import type { KnowledgeWarehouse } from '@/api/knowledge'
import type { ModelConfig } from '@/api/modelManagement'
import { getFileIcon } from '@/utils/fileUtils'
import { attachGenieHoverPill } from '@/utils/genieMenu'
import { dismissActionTooltip } from '@/utils/actionTooltip'

export interface ComposerSkillItem {
  name: string
  description?: string
  category?: string
}

export interface ComposerFileItem {
  file_id: string
  filename: string
  status: 'uploading' | 'success' | 'error'
}

interface Props {
  modelValue: string
  quotedTexts?: string[]
  variant?: 'hero' | 'dock'
  placeholder?: string
  typewriterPrompts?: string[]
  uploadedFiles: ComposerFileItem[]
  selectedSkills: ComposerSkillItem[]
  skillSuggestions: ComposerSkillItem[]
  skillSuggestVisible: boolean
  skillSuggestLoading: boolean
  skillMentionQuery: string
  selectedWarehouse: KnowledgeWarehouse | null
  warehouses: KnowledgeWarehouse[]
  modelList: ModelConfig[]
  modelListLoading: boolean
  selectedModelLabel: string
  isStreaming: boolean
  isTyping: boolean
  showStopIcon: boolean
  isRecording: boolean
  isTranscriptionConnecting: boolean
}

const props = withDefaults(defineProps<Props>(), {
  quotedTexts: () => [],
  variant: 'dock',
  placeholder: '输入 @ 选择技能，Enter 发送，Shift+Enter 换行...',
  typewriterPrompts: () => [
    '帮我总结最近七天盗窃警情有哪些特点...',
    '出警现场处置规范于流程...',
    '多维度查询人员相关信息...',
    '对于今天的线索生成分析研判报告...',
  ],
})

const emit = defineEmits<{
  'update:modelValue': [value: string]
  send: []
  stop: []
  uploadClick: []
  removeFile: [filename: string]
  removeQuote: [index: number]
  retryFile: [filename: string]
  openSkillPicker: []
  selectSkill: [skill: ComposerSkillItem]
  removeSkill: [skillName: string]
  selectWarehouse: [warehouse: KnowledgeWarehouse | null]
  selectModel: [modelName: string]
  toggleVoice: []
  paste: [event: ClipboardEvent]
}>()

const hostRef = ref<HTMLDivElement | null>(null)
const textareaRef = ref<HTMLTextAreaElement | null>(null)
const isFocused = ref(false)
const isComposing = ref(false)
const isShaking = ref(false)
const warehousePopoverVisible = ref(false)
const modelPopoverVisible = ref(false)
const modelTriggerRef = ref<HTMLElement | null>(null)
const warehouseMenuRef = ref<HTMLElement | null>(null)
const modelMenuRef = ref<HTMLElement | null>(null)

watch(modelPopoverVisible, (visible) => {
  if (visible && modelTriggerRef.value) dismissActionTooltip(modelTriggerRef.value)
}, { flush: 'post' })
const skillListRef = ref<HTMLElement | null>(null)

const popoverPillCleanups = new Map<'warehouse' | 'model' | 'skill', () => void>()

const onPopoverBeforeEnter = (key: 'warehouse' | 'model', contentEl: HTMLElement | null) => {
  popoverPillCleanups.get(key)?.()
  popoverPillCleanups.delete(key)
  if (contentEl) {
    popoverPillCleanups.set(key, attachGenieHoverPill(contentEl, '.composer-pop-option'))
  }
}

const onPopoverBeforeLeave = (key: 'warehouse' | 'model') => {
  popoverPillCleanups.get(key)?.()
  popoverPillCleanups.delete(key)
}

watch(
  [() => props.skillSuggestVisible, () => props.skillSuggestions.length],
  ([visible]) => {
    popoverPillCleanups.get('skill')?.()
    popoverPillCleanups.delete('skill')
    if (visible) {
      nextTick(() => {
        if (skillListRef.value) {
          popoverPillCleanups.set(
            'skill',
            attachGenieHoverPill(skillListRef.value, '.skill-mention-item'),
          )
        }
      })
    }
  },
  { immediate: true },
)

let shakeTimer: number | null = null

const fallbackPlaceholder = computed(() => props.placeholder)
const selectedSkillNames = computed(() => new Set(props.selectedSkills.map((s) => s.name)))

const hasSendableContent = computed(
  () =>
    props.modelValue.trim().length > 0 ||
    props.quotedTexts.length > 0 ||
    props.uploadedFiles.some((f) => f.status === 'success'),
)

const typedPlaceholder = ref('')
let twTimer: number | null = null
let twPromptIndex = 0
let twCharIndex = 0
let twDeleting = false

const showTypewriterOverlay = computed(
  () =>
    props.variant === 'hero' &&
    !props.modelValue &&
    !props.quotedTexts.length &&
    !isFocused.value &&
    !props.isRecording &&
    props.typewriterPrompts.length > 0,
)

const clearTypewriterTimer = () => {
  if (twTimer !== null) {
    window.clearTimeout(twTimer)
    twTimer = null
  }
}

const scheduleTypewriterStep = () => {
  clearTypewriterTimer()
  if (!showTypewriterOverlay.value || typeof window === 'undefined') return

  const reduced = window.matchMedia?.('(prefers-reduced-motion: reduce)').matches
  const prompts = props.typewriterPrompts
  const activePrompt = prompts[twPromptIndex % prompts.length] || ''
  if (reduced) {
    typedPlaceholder.value = activePrompt
    return
  }

  if (!twDeleting) {
    twCharIndex = Math.min(activePrompt.length, twCharIndex + 1)
    typedPlaceholder.value = activePrompt.slice(0, twCharIndex)
    if (twCharIndex >= activePrompt.length) {
      twDeleting = true
      twTimer = window.setTimeout(scheduleTypewriterStep, 1800)
      return
    }
    twTimer = window.setTimeout(scheduleTypewriterStep, 52)
  } else {
    twCharIndex = Math.max(0, twCharIndex - 2)
    typedPlaceholder.value = activePrompt.slice(0, twCharIndex)
    if (twCharIndex === 0) {
      twDeleting = false
      twPromptIndex = (twPromptIndex + 1) % prompts.length
      twTimer = window.setTimeout(scheduleTypewriterStep, 320)
      return
    }
    twTimer = window.setTimeout(scheduleTypewriterStep, 28)
  }
}

watch(showTypewriterOverlay, (shouldRun) => {
  if (shouldRun) {
    scheduleTypewriterStep()
  } else {
    clearTypewriterTimer()
  }
})

const autoResizeTextarea = () => {
  const el = textareaRef.value
  if (!el) return
  el.style.height = 'auto'
  const minHeight = props.variant === 'hero' ? 62 : 36
  const maxHeight = props.variant === 'hero' ? 200 : 168
  const nextHeight = Math.max(minHeight, Math.min(el.scrollHeight, maxHeight))
  el.style.height = `${nextHeight}px`
}

watch(
  () => props.modelValue,
  () => {
    nextTick(autoResizeTextarea)
  },
)

watch(
  () => props.variant,
  () => {
    nextTick(autoResizeTextarea)
  },
)

const handlePointerMove = (event: MouseEvent) => {
  const el = hostRef.value
  if (!el) return
  const rect = el.getBoundingClientRect()
  const mx = event.clientX - rect.left
  const my = event.clientY - rect.top
  el.style.setProperty('--mx', `${Math.round(mx)}px`)
  el.style.setProperty('--my', `${Math.round(my)}px`)
  el.style.setProperty('--spotlight-opacity', '1')
}

const handlePointerLeave = () => {
  const el = hostRef.value
  if (!el) return
  el.style.setProperty('--spotlight-opacity', '0')
}

const triggerShake = () => {
  if (shakeTimer !== null) {
    window.clearTimeout(shakeTimer)
  }
  isShaking.value = false
  nextTick(() => {
    isShaking.value = true
    shakeTimer = window.setTimeout(() => {
      isShaking.value = false
    }, 460)
  })
}

const handleInput = (event: Event) => {
  const target = event.target as HTMLTextAreaElement
  emit('update:modelValue', target.value)
}

const handleFocus = () => {
  isFocused.value = true
}

const handleBlur = () => {
  isFocused.value = false
}

const handleSendClick = () => {
  if (!props.modelValue.trim() && !props.quotedTexts.length) {
    triggerShake()
    textareaRef.value?.focus()
    return
  }
  emit('send')
}

const handleKeyDown = (event: KeyboardEvent) => {
  if (isComposing.value || event.isComposing) return

  if (event.key === 'Enter' && !event.shiftKey) {
    event.preventDefault()
    if (props.isStreaming || props.isTyping) {
      return
    }
    handleSendClick()
  }
}

const handleChooseWarehouse = (wh: KnowledgeWarehouse | null) => {
  warehousePopoverVisible.value = false
  emit('selectWarehouse', wh)
  nextTick(() => textareaRef.value?.focus())
}

const handleChooseModel = (name: string) => {
  modelPopoverVisible.value = false
  emit('selectModel', name)
  nextTick(() => textareaRef.value?.focus())
}

const focus = () => {
  textareaRef.value?.focus()
}

onMounted(() => {
  autoResizeTextarea()
  if (showTypewriterOverlay.value) {
    scheduleTypewriterStep()
  }
})

onBeforeUnmount(() => {
  clearTypewriterTimer()
  popoverPillCleanups.forEach((cleanup) => cleanup())
  popoverPillCleanups.clear()
  if (shakeTimer !== null) {
    window.clearTimeout(shakeTimer)
  }
})

defineExpose({
  focus,
  triggerShake,
  textareaRef,
})
</script>

<style scoped>
.border-beam-host.composer-card {
  --mx: -200px;
  --my: -200px;
  --spotlight-opacity: 0;
  --beam-radius: 26px;
  --beam-strength: 0.78;
  --beam-c1: #60a5fa;
  --beam-c2: #38bdf8;
  --beam-c3: #c084fc;
  --beam-c4: #e879f9;
  --beam-c5: #34d399;
  position: relative;
  width: 100%;
  border-radius: var(--beam-radius);
  isolation: isolate;
  box-shadow:
    0 0 32px 4px rgba(147, 197, 253, 0.36),
    0 12px 36px rgba(30, 64, 175, 0.08);
  transition:
    transform 0.35s cubic-bezier(0.16, 1, 0.3, 1),
    box-shadow 0.5s cubic-bezier(0.22, 1, 0.36, 1);
}

.border-beam-host.composer-card.is-dock {
  --beam-radius: 22px;
}

/* hover 与聚焦采用 Web_AI 的 Symboolic 悬停发光与微抬效果（无流动线条） */
.border-beam-host.composer-card:hover,
.border-beam-host.composer-card.is-focused {
  transform: translateY(-2px);
  box-shadow:
    0 0 52px 14px rgba(147, 197, 253, 0.48),
    0 0 85px 22px rgba(219, 234, 254, 0.64);
}

.border-beam-host.composer-card:hover .composer-surface,
.border-beam-host.composer-card.is-focused .composer-surface {
  border-color: #6366f1;
}

.border-beam-host.composer-card.is-active {
  box-shadow:
    0 0 42px 8px rgba(165, 180, 252, 0.38),
    0 14px 38px rgba(30, 64, 175, 0.1);
}

.border-beam-host.composer-card.is-active .composer-surface {
  background: rgba(255, 255, 255, 0.84);
  border-color: transparent;
}

.border-beam-host.composer-card.is-shake {
  animation: composerShake 420ms cubic-bezier(0.36, 0.07, 0.19, 0.97);
}

@keyframes composerShake {
  10%,
  90% {
    transform: translate3d(-2px, 0, 0);
  }
  20%,
  80% {
    transform: translate3d(4px, 0, 0);
  }
  30%,
  50%,
  70% {
    transform: translate3d(-5px, 0, 0);
  }
  40%,
  60% {
    transform: translate3d(5px, 0, 0);
  }
}

/* 轻量指针氛围高光 */
.composer-pointer-glow {
  position: absolute;
  inset: 0;
  border-radius: inherit;
  pointer-events: none;
  z-index: 3;
  opacity: var(--spotlight-opacity);
  background: radial-gradient(
    260px circle at var(--mx) var(--my),
    rgba(99, 102, 241, 0.14) 0%,
    rgba(56, 189, 248, 0.06) 45%,
    transparent 74%
  );
  transition: opacity 0.24s ease;
}

/* 外部呼吸柔光晕层（仅在问答流式态呈现柔和幻彩呼吸，日常 hover 保持干净箱阴影发光） */
.border-beam-bloom {
  position: absolute;
  inset: -6px;
  border-radius: calc(var(--beam-radius) + 6px);
  pointer-events: none;
  z-index: 0;
  opacity: 0;
  transition: opacity 0.35s ease;
}

.border-beam-host.is-active .border-beam-bloom {
  background: conic-gradient(
    from 315deg,
    rgba(96, 165, 250, 0.38) 0deg,
    rgba(56, 189, 248, 0.42) 86deg,
    rgba(52, 211, 153, 0.34) 178deg,
    rgba(192, 132, 252, 0.42) 268deg,
    rgba(244, 114, 182, 0.38) 318deg,
    rgba(96, 165, 250, 0.38) 360deg
  );
  filter: blur(18px);
  animation: bloomColorfulBreath 2.2s ease-in-out infinite;
}

@keyframes bloomColorfulBreath {
  0%,
  100% {
    opacity: 0.25;
    transform: scale(0.985);
  }
  50% {
    opacity: 0.72;
    transform: scale(1.015);
  }
}

/* 问答流式态：2px 幻彩呼吸边框环 */
.border-beam-ring {
  position: absolute;
  inset: -1px;
  border-radius: calc(var(--beam-radius) + 1px);
  padding: 2px;
  overflow: hidden;
  pointer-events: none;
  z-index: 4;
  opacity: 0;
  -webkit-mask:
    linear-gradient(#fff 0 0) content-box,
    linear-gradient(#fff 0 0);
  -webkit-mask-composite: xor;
  mask:
    linear-gradient(#fff 0 0) content-box,
    linear-gradient(#fff 0 0);
  mask-composite: exclude;
  transition: opacity 280ms ease;
}

.border-beam-ring::after {
  content: '';
  position: absolute;
  inset: 0;
  background: conic-gradient(
    from 315deg,
    #60a5fa 0deg,
    #38bdf8 72deg,
    #34d399 144deg,
    #f472b6 224deg,
    #c084fc 296deg,
    #60a5fa 360deg
  );
  animation: beamPulseBreath 2.2s ease-in-out infinite;
  animation-play-state: paused;
}

.border-beam-host.is-active .border-beam-ring {
  opacity: 1;
}

.border-beam-host.is-active .border-beam-ring::after {
  animation-play-state: running;
}

@supports not (
  (background: conic-gradient(red, blue)) and
    ((mask-composite: exclude) or (-webkit-mask-composite: xor))
) {
  .border-beam-ring {
    padding: 0;
    border: 2px solid var(--fg-accent);
    -webkit-mask: none;
    mask: none;
  }

  .border-beam-ring::after {
    content: none;
  }

  .border-beam-host.is-active .border-beam-ring {
    animation: beamPulseBreath 2.2s ease-in-out infinite;
  }
}

@keyframes beamPulseBreath {
  0%,
  100% {
    opacity: 0.38;
    filter: saturate(1.05) hue-rotate(0deg);
  }
  50% {
    opacity: 1;
    filter: saturate(1.25) hue-rotate(22deg);
  }
}

/* 问答流式态：浅色模式柔和清透的幻彩内蕴呼吸光叶 */
.border-beam-inner-pulse {
  position: absolute;
  inset: 0;
  border-radius: inherit;
  overflow: hidden;
  pointer-events: none;
  z-index: 1;
  opacity: 0;
  box-shadow: inset 0 0 22px rgba(96, 165, 250, 0.14);
  transition: opacity 320ms ease;
}

.border-beam-inner-pulse::before,
.border-beam-inner-pulse::after {
  content: '';
  position: absolute;
  inset: -12px;
  pointer-events: none;
  filter: blur(20px);
  animation-play-state: paused;
}

.border-beam-inner-pulse::before {
  background:
    radial-gradient(54% 64% at 88% 8%, rgba(56, 189, 248, 0.28) 0%, transparent 72%),
    radial-gradient(52% 60% at 14% 92%, rgba(244, 114, 182, 0.22) 0%, transparent 74%);
  animation: pulseLobeA 2.2s ease-in-out infinite;
}

.border-beam-inner-pulse::after {
  background:
    radial-gradient(52% 62% at 86% 92%, rgba(52, 211, 153, 0.22) 0%, transparent 74%),
    radial-gradient(48% 58% at 12% 10%, rgba(168, 85, 247, 0.22) 0%, transparent 70%);
  animation: pulseLobeB 2.2s ease-in-out infinite;
}

.border-beam-host.is-active .border-beam-inner-pulse {
  opacity: 1;
}

.border-beam-host.is-active .border-beam-inner-pulse::before,
.border-beam-host.is-active .border-beam-inner-pulse::after {
  animation-play-state: running;
}

@keyframes pulseLobeA {
  0%,
  100% {
    opacity: 0.35;
    transform: scale(0.92) translate(0, 0);
  }
  50% {
    opacity: 1;
    transform: scale(1.08) translate(-5px, 3px);
  }
}

@keyframes pulseLobeB {
  0%,
  100% {
    opacity: 1;
    transform: scale(1.06) translate(4px, -3px);
  }
  50% {
    opacity: 0.35;
    transform: scale(0.92) translate(0, 0);
  }
}

/* 顶部高光镜面肋条 */
.composer-focus-rib {
  position: absolute;
  top: 0;
  left: 24px;
  right: 24px;
  height: 1px;
  z-index: 4;
  pointer-events: none;
  background: linear-gradient(
    90deg,
    transparent 0%,
    rgba(255, 255, 255, 0.85) 35%,
    rgba(56, 189, 248, 0.72) 50%,
    rgba(255, 255, 255, 0.85) 65%,
    transparent 100%
  );
  opacity: 0.48;
  transition: opacity 0.24s ease;
}

.border-beam-host:hover .composer-focus-rib,
.border-beam-host.is-focused .composer-focus-rib {
  opacity: 0.95;
}

.border-beam-host.is-active .composer-focus-rib {
  opacity: 0;
}

/* 卡片玻璃主体 */
.composer-surface {
  position: relative;
  z-index: 3;
  border-radius: inherit;
  background: var(--fg-glass-strong, rgba(255, 255, 255, 0.88));
  border: 1px solid var(--fg-glass-border, rgba(147, 197, 253, 0.56));
  backdrop-filter: blur(26px) saturate(165%);
  -webkit-backdrop-filter: blur(26px) saturate(165%);
  padding: 14px 16px 12px;
  display: flex;
  flex-direction: column;
  gap: 8px;
  overflow: visible;
  transition:
    border-color 0.24s ease,
    background 0.24s ease;
}

.composer-surface > :not(.border-beam-inner-pulse) {
  position: relative;
  z-index: 2;
}

.border-beam-host.is-hero .composer-surface {
  padding: 18px 20px 14px;
}

/* 标签芯片区 */
.composer-chips-bar {
  display: flex;
  flex-wrap: wrap;
  gap: 7px;
  padding-bottom: 4px;
}

.composer-chip {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  max-width: 240px;
  padding: 4px 10px;
  border-radius: 999px;
  font-size: 12px;
  font-weight: 600;
  border: 1px solid var(--fg-glass-border, rgba(147, 197, 253, 0.5));
  background: rgba(59, 130, 246, 0.08);
  color: var(--fg-text-main, #0f172a);
}

.composer-chip.is-warehouse {
  background: rgba(14, 165, 233, 0.12);
  border-color: rgba(14, 165, 233, 0.32);
  color: #0284c7;
}

.composer-chip.is-skill {
  background: rgba(37, 99, 235, 0.12);
  border-color: rgba(37, 99, 235, 0.3);
  color: #1d4ed8;
}

.composer-chip.is-error {
  background: rgba(239, 68, 68, 0.1);
  border-color: rgba(239, 68, 68, 0.32);
  color: #ef4444;
}

.composer-chip__at {
  font-weight: 800;
}

.composer-chip__file-icon {
  width: 15px;
  height: 15px;
  object-fit: contain;
}

.composer-chip__label {
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.composer-chip__close,
.composer-chip__retry {
  border: none;
  background: transparent;
  color: inherit;
  opacity: 0.72;
  cursor: pointer;
  padding: 0;
  display: inline-flex;
  align-items: center;
}

.composer-chip__close:hover,
.composer-chip__retry:hover {
  opacity: 1;
}

.composer-quotes {
  display: grid;
  gap: 6px;
  max-height: 132px;
  margin: 0;
  padding: 0;
  overflow-y: auto;
  list-style: none;
}

.composer-quote {
  display: grid;
  grid-template-columns: 15px minmax(0, 1fr) auto;
  align-items: start;
  gap: 8px;
  padding: 4px 5px 4px 10px;
  border-inline-start: 3px solid var(--fg-accent);
  border-radius: 8px;
  background: var(--fg-accent-soft);
  color: var(--fg-text-sub);
}

.composer-quote__icon {
  width: 15px;
  height: 15px;
  margin-top: 8px;
  color: var(--fg-accent);
}

.composer-quote__text {
  display: -webkit-box;
  margin: 5px 0;
  overflow: hidden;
  overflow-wrap: anywhere;
  white-space: pre-wrap;
  -webkit-box-orient: vertical;
  -webkit-line-clamp: 2;
  font-size: 13px;
  line-height: 1.55;
}

.composer-quote__remove {
  display: grid;
  width: 30px;
  height: 30px;
  place-items: center;
  padding: 0;
  border: 0;
  border-radius: 6px;
  background: transparent;
  color: var(--fg-text-muted);
  cursor: pointer;
}

.composer-quote__remove svg {
  width: 14px;
  height: 14px;
}

.composer-quote__remove:hover,
.composer-quote__remove:focus-visible {
  background: var(--fg-accent-soft);
  color: var(--fg-accent);
}

.composer-quote__remove:focus-visible {
  outline: 2px solid var(--fg-accent);
  outline-offset: -2px;
}

/* 输入与打字机占位 */
.composer-input-wrap {
  position: relative;
  width: 100%;
}

.symboolic-typewriter {
  position: absolute;
  inset: 0;
  pointer-events: none;
  font-size: 15px;
  line-height: 1.65;
  color: var(--fg-text-muted, #64748b);
  display: flex;
  align-items: flex-start;
  padding-top: 1px;
  overflow: hidden;
}

.symboolic-typewriter__cursor {
  display: inline-block;
  width: 2px;
  height: 18px;
  margin-left: 3px;
  margin-top: 3px;
  border-radius: 2px;
  background: var(--fg-accent, #2563eb);
  animation: twCursorBlink 0.9s steps(2) infinite;
}

@keyframes twCursorBlink {
  0%,
  100% {
    opacity: 1;
  }
  50% {
    opacity: 0;
  }
}

.composer-textarea {
  width: 100%;
  border: none;
  outline: none;
  resize: none;
  background: transparent;
  color: var(--fg-text-main, #0f172a);
  font-family: inherit;
  font-size: 14.5px;
  line-height: 1.62;
  padding: 0;
  min-height: 36px;
  max-height: 168px;
  overflow-y: auto;
}

.composer-textarea.is-hero {
  font-size: 15px;
  min-height: 62px;
  max-height: 200px;
}

.composer-textarea::placeholder {
  color: var(--fg-text-muted, #64748b);
  opacity: 0.85;
}

/* 底部工具栏 */
.composer-toolbar {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
  padding-top: 4px;
}

.composer-toolbar__left,
.composer-toolbar__right {
  display: flex;
  align-items: center;
  gap: 7px;
  flex-wrap: wrap;
}

.composer-tool-btn,
.model-picker-trigger,
.composer-mic-btn {
  position: relative;
  height: 34px;
  padding: 0 11px;
  border-radius: 11px;
  border: 1px solid var(--fg-glass-border, rgba(148, 197, 255, 0.44));
  background: var(--fg-card-bg, rgba(255, 255, 255, 0.72));
  color: var(--fg-text-sub, #334155);
  font-size: 12.5px;
  font-weight: 600;
  display: inline-flex;
  align-items: center;
  gap: 6px;
  cursor: pointer;
  transition: all 0.2s cubic-bezier(0.22, 1, 0.36, 1);
}

.composer-tool-btn:hover,
.composer-mic-btn:hover:not(:disabled) {
  border-color: var(--fg-accent, #2563eb);
  color: var(--fg-accent, #2563eb);
  background: var(--fg-card-hover, #ffffff);
  transform: translateY(-1px);
}

.composer-tool-btn.is-active {
  border-color: var(--fg-accent, #2563eb);
  background: var(--fg-accent-soft, rgba(37, 99, 235, 0.12));
  color: var(--fg-accent, #2563eb);
}

.composer-tool-at {
  font-size: 14px;
  font-weight: 800;
  line-height: 1;
}

.model-picker-trigger {
  gap: 7px;
  padding: 0 9px;
  border-radius: 10px;
  color: var(--fg-text-main, #0f172a);
  background: var(--fg-glass-strong, rgba(255, 255, 255, 0.88));
  transition:
    background 0.18s ease,
    border-color 0.18s ease;
}

.model-picker-trigger:hover,
.model-picker-trigger.is-open {
  border-color: var(--fg-accent, #2563eb);
  background: var(--fg-card-hover, #fff);
}

.model-picker-trigger:focus-visible {
  outline: 2px solid var(--fg-accent, #2563eb);
  outline-offset: 2px;
}

.model-picker-icon {
  flex: 0 0 auto;
  color: var(--fg-accent, #2563eb);
  font-size: 16px;
}

.model-picker-label {
  max-width: 128px;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.model-picker-arrow {
  flex: 0 0 auto;
  color: var(--fg-text-muted, #64748b);
  font-size: 11px;
  transition: transform 0.18s ease;
}

.model-picker-trigger.is-open .model-picker-arrow {
  transform: rotate(180deg);
}

.model-picker-trigger[data-tooltip-suspended] > .symboolic-tip {
  visibility: hidden;
}

.composer-mic-btn {
  width: 34px;
  padding: 0;
  justify-content: center;
}

.composer-mic-btn.is-recording {
  border-color: rgba(239, 68, 68, 0.55);
  background: rgba(239, 68, 68, 0.14);
  color: #ef4444;
  animation: micPulse 1.3s ease-in-out infinite;
}

@keyframes micPulse {
  0%,
  100% {
    box-shadow: 0 0 0 0 rgba(239, 68, 68, 0.36);
  }
  70% {
    box-shadow: 0 0 0 8px rgba(239, 68, 68, 0);
  }
}

.mic-stop-square {
  width: 10px;
  height: 10px;
  border-radius: 2px;
  background: #ef4444;
}

/* 主发送 / 停止按钮 */
.composer-send-btn {
  position: relative;
  width: 36px;
  height: 36px;
  border-radius: 12px;
  border: none;
  background: rgba(148, 163, 184, 0.24);
  color: var(--fg-text-muted, #64748b);
  display: inline-flex;
  align-items: center;
  justify-content: center;
  cursor: pointer;
  transition: all 0.22s cubic-bezier(0.22, 1, 0.36, 1);
}

.composer-send-btn.is-ready {
  background: linear-gradient(135deg, #2563eb 0%, #1d4ed8 56%, #0284c7 100%);
  color: #ffffff;
  box-shadow: 0 8px 20px rgba(37, 99, 235, 0.34);
}

.composer-send-btn.is-ready:hover {
  transform: translateY(-1px) scale(1.03);
  box-shadow: 0 12px 26px rgba(37, 99, 235, 0.42);
}

.composer-send-btn.is-stop {
  background: linear-gradient(135deg, #0ea5e9 0%, #2563eb 100%);
  color: #ffffff;
  box-shadow: 0 8px 20px rgba(14, 165, 233, 0.32);
}

.stop-square-glyph {
  width: 11px;
  height: 11px;
  border-radius: 2.5px;
  background: #ffffff;
}

/* @技能自动完成面板（Genie Surface） */
.skill-mention-panel {
  position: absolute;
  left: 0;
  right: 0;
  bottom: calc(100% + 10px);
  z-index: 45;
  border-radius: 20px;
  background: var(--genie-surface-bg, var(--fg-popover-bg, rgba(255, 255, 255, 0.94)));
  border: 1px solid var(--genie-surface-border, var(--fg-popover-border, rgba(147, 197, 253, 0.56)));
  box-shadow: var(--genie-surface-shadow, var(--fg-glass-shadow));
  backdrop-filter: blur(24px) saturate(165%);
  -webkit-backdrop-filter: blur(24px) saturate(165%);
  padding: 8px;
  overflow: hidden;
  transform-origin: center bottom;
}

.skill-mention-panel__list {
  position: relative;
  display: flex;
  flex-direction: column;
  gap: 2px;
  max-height: min(360px, calc(100vh - 160px));
  overflow-y: auto;
  overscroll-behavior: contain;
  scrollbar-width: thin;
  scrollbar-color: var(--fg-text-muted, #64748b) transparent;
}

.skill-mention-panel__list::-webkit-scrollbar {
  width: 6px;
}

.skill-mention-panel__list::-webkit-scrollbar-thumb {
  border-radius: 999px;
  background: var(--fg-text-muted, #64748b);
}

.skill-mention-item {
  position: relative;
  z-index: 1;
  width: 100%;
  min-height: 38px;
  border: none;
  border-radius: 12px;
  padding: 7px 10px;
  background: transparent;
  color: var(--fg-text-main, #0f172a);
  font: inherit;
  display: flex;
  align-items: center;
  justify-content: flex-start;
  gap: 10px;
  text-align: left;
  cursor: pointer;
  transition:
    color 0.14s ease,
    background-color 0.14s ease;
}

.skill-mention-item:hover {
  background: transparent;
}

.skill-mention-item:focus-visible {
  outline: 2px solid var(--fg-accent, #2563eb);
  outline-offset: -2px;
}

.skill-mention-item.is-selected {
  background: var(--fg-accent-soft);
}

.skill-mention-item__left {
  display: inline-flex;
  align-items: center;
  gap: 8px;
  flex: 0 1 auto;
  min-width: 0;
  max-width: 42%;
}

.skill-mention-item__at {
  width: 22px;
  height: 22px;
  border-radius: 7px;
  background: rgba(37, 99, 235, 0.12);
  color: var(--fg-accent, #2563eb);
  font-size: 12.5px;
  font-weight: 800;
  line-height: 1;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  flex-shrink: 0;
  transition:
    background-color 0.14s ease,
    color 0.14s ease;
}

.skill-mention-item:hover .skill-mention-item__at,
.skill-mention-item.is-selected .skill-mention-item__at {
  background: rgba(37, 99, 235, 0.2);
}

.skill-mention-item__name {
  min-width: 0;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
  font-size: 13.5px;
  font-weight: 600;
  line-height: 1.35;
  color: var(--fg-text-main, #0f172a);
  transition: color 0.14s ease;
}

.skill-mention-item:hover .skill-mention-item__name,
.skill-mention-item.is-selected .skill-mention-item__name {
  color: var(--fg-accent, #2563eb);
}

.skill-mention-item__cat {
  flex-shrink: 0;
  margin-left: auto;
  padding: 1px 7px;
  border-radius: 999px;
  border: 1px solid rgba(148, 163, 184, 0.18);
  background: rgba(148, 163, 184, 0.1);
  color: var(--fg-text-muted, #64748b);
  font-size: 11px;
  font-weight: 500;
  line-height: 1.5;
  white-space: nowrap;
}

.skill-mention-item__check {
  flex-shrink: 0;
  font-size: 13px;
  color: var(--fg-accent, #2563eb);
}

.skill-mention-item__right {
  flex: 1 1 0;
  min-width: 0;
  display: flex;
  align-items: center;
  justify-content: flex-start;
  gap: 12px;
}

.skill-mention-item__desc {
  flex: 1 1 auto;
  min-width: 0;
  text-align: left;
  font-size: 12px;
  line-height: 1.4;
  color: var(--fg-text-muted, #64748b);
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}

:global(.skill-mention-description-tooltip.el-popper) {
  max-width: min(360px, calc(100vw - 32px));
  max-height: min(320px, calc(100vh - 32px));
  overflow-y: auto;
  overflow-wrap: anywhere;
  white-space: normal;
}

.skill-mention-panel__empty {
  padding: 18px 12px;
  text-align: center;
  font-size: 12.5px;
  color: var(--fg-text-muted);
}

/* Popover 内容菜单 */
.composer-pop-menu {
  position: relative;
  display: flex;
  flex-direction: column;
  gap: 3px;
}

.composer-pop-menu__title {
  position: relative;
  z-index: 1;
  padding: 4px 10px 8px;
  font-size: 12px;
  font-weight: 700;
  color: var(--fg-text-muted);
  border-bottom: 1px solid var(--fg-glass-border);
  margin-bottom: 4px;
}

.composer-pop-option {
  position: relative;
  z-index: 1;
  width: 100%;
  border: none;
  border-radius: 12px;
  padding: 8px 10px;
  background: transparent;
  color: var(--fg-text-main);
  font-size: 13px;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
  text-align: left;
  cursor: pointer;
  transition: color 0.14s ease;
}

.composer-pop-option:hover {
  background: transparent;
  color: var(--fg-accent);
}

.composer-pop-option.is-selected {
  background: var(--fg-accent-soft);
  color: var(--fg-accent);
  font-weight: 650;
}

.composer-pop-empty {
  padding: 14px;
  text-align: center;
  font-size: 12.5px;
  color: var(--fg-text-muted);
}

/* 深色模式适配（完整选择器放入 :global，避免剥离到 html） */
:global(html[data-theme='dark'] .composer-chip.is-warehouse) {
  color: #7dd3fc;
}

:global(html[data-theme='dark'] .composer-chip.is-skill) {
  color: #93c5fd;
}

:global(html[data-theme='dark'] .skill-mention-item__at) {
  background: rgba(59, 130, 246, 0.2);
  color: #93c5fd;
}

:global(html[data-theme='dark'] .skill-mention-item:hover .skill-mention-item__at),
:global(html[data-theme='dark'] .skill-mention-item.is-selected .skill-mention-item__at) {
  background: rgba(59, 130, 246, 0.3);
}

:global(html[data-theme='dark'] .skill-mention-item__cat) {
  background: rgba(148, 163, 184, 0.14);
  border-color: rgba(148, 163, 184, 0.2);
}

:global(html[data-theme='dark'] .border-beam-host.composer-card) {
  box-shadow:
    0 0 40px 6px rgba(99, 102, 241, 0.2),
    0 16px 40px rgba(0, 0, 0, 0.5);
}

:global(html[data-theme='dark'] .border-beam-host.composer-card:hover),
:global(html[data-theme='dark'] .border-beam-host.composer-card.is-focused) {
  box-shadow:
    0 0 58px 16px rgba(129, 140, 248, 0.38),
    0 0 95px 28px rgba(49, 46, 129, 0.45);
}

:global(html[data-theme='dark'] .border-beam-host.composer-card:hover .composer-surface),
:global(html[data-theme='dark'] .border-beam-host.composer-card.is-focused .composer-surface) {
  border-color: #818cf8;
}

:global(html[data-theme='dark'] .border-beam-host.composer-card.is-active .composer-surface) {
  background: rgba(18, 22, 38, 0.84);
  border-color: transparent;
}

:global(html[data-theme='dark'] .border-beam-inner-pulse::before) {
  background:
    radial-gradient(58% 68% at 88% 8%, rgba(56, 189, 248, 0.56) 0%, transparent 72%),
    radial-gradient(56% 64% at 14% 92%, rgba(232, 121, 249, 0.48) 0%, transparent 74%);
}

:global(html[data-theme='dark'] .border-beam-inner-pulse::after) {
  background:
    radial-gradient(56% 66% at 86% 92%, rgba(52, 211, 153, 0.5) 0%, transparent 74%),
    radial-gradient(52% 62% at 12% 10%, rgba(96, 165, 250, 0.44) 0%, transparent 70%);
}

:global(.skill-pop-enter-active) {
  animation: genieCardOpenTop 0.47s linear both;
}

:global(.skill-pop-leave-active) {
  animation: genieCardCloseTop 0.175s linear both;
}

:global(.skill-pop-enter-active) .genie-menu-content {
  animation: genieContentOpen 0.47s linear both;
}

:global(.skill-pop-leave-active) .genie-menu-content {
  animation: genieContentClose 0.175s linear both;
}

@media (max-width: 768px) {
  .model-picker-label {
    max-width: 82px;
  }
  .composer-tool-btn__text {
    display: none;
  }
  .skill-mention-item {
    gap: 10px;
  }
  .skill-mention-item__left {
    max-width: 50%;
  }
  .skill-mention-item__cat {
    display: none;
  }
}

@media (prefers-reduced-motion: reduce) {
  .model-picker-trigger,
  .model-picker-arrow,
  .skill-mention-item,
  .skill-mention-item__at,
  .skill-mention-item__name {
    transition: none;
  }

  :global(.skill-pop-enter-active),
  :global(.skill-pop-leave-active),
  :global(.skill-pop-enter-active) .genie-menu-content,
  :global(.skill-pop-leave-active) .genie-menu-content {
    animation: none !important;
  }

  .symboolic-typewriter__cursor {
    animation: none !important;
  }
}
</style>
