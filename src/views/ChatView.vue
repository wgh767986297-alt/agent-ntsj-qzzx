<template>
  <div class="ai-assistant-app">
    <!-- 柔和点阵氛围底纹（无 WebGL 丝绸背景） -->
    <div class="ambient-dot-grid" aria-hidden="true"></div>

    <!-- 左侧浮动玻璃侧边栏 -->
    <GroupedSidebarNav
      ref="sidebarNavRef"
      v-model:mobile-open="mobileDrawerOpen"
      :show-knowledge-base="showKnowledgeBaseEntry"
      :is-knowledge-base-active="showKnowledgeBase"
      :is-skill-market-active="isSkillMarket"
      :is-drawer-open="attachmentDialogVisible"
      :user-display-name="userDisplayName"
      :user-department="userDepartment"
      :show-admin-management="showAdminManagement"
      @nav-click="handleNavClick"
      @submenu-click="handleSubmenuClick"
      @new-chat="handleNewChat"
      @history-click="handleHistoryClick"
      @attachment-center="handleToggleAttachmentCenter"
      @knowledge-base="handleOpenKnowledgeBase"
      @skill-market="handleOpenSkillMarket"
      @system-settings="handleSystemSettings"
      @admin-management="handleAdminManagement"
      @usage="router.push('/usage')"
      @logout="handleLogout"
    />

    <!-- 右侧主工作区（采用 Flex 挤压布局，右侧抽屉展开时推挤中间区域） -->
    <main class="main-content">
      <div class="workspace-center">
        <!-- 移动端打开菜单浮动按钮 -->
        <button
          type="button"
          class="mobile-floating-menu-btn symboolic-action tip-left tip-bottom"
          aria-label="打开导航菜单"
          @click="mobileDrawerOpen = true"
        >
          <el-icon><Menu /></el-icon>
          <span class="symboolic-tip">展开菜单</span>
        </button>

        <div v-if="isSkillMarket" class="skill-market-shell">
          <SkillMarketView @use-skill="handleUseMarketSkill" />
        </div>

        <!-- 知识库嵌入视图 -->
        <div v-else-if="showKnowledgeBase" class="knowledge-base-shell">
          <div class="kb-floating-bar">
            <button
              type="button"
              class="kb-back-btn symboolic-action tip-left"
              @click="showKnowledgeBase = false"
            >
              <el-icon><ArrowLeft /></el-icon>
              <span>返回对话工作台</span>
              <span class="symboolic-tip">退出知识库回到对话</span>
            </button>
          </div>
          <KnowledgeBaseView embedded class="knowledge-base-embed" />
        </div>

        <!-- 欢迎视图（精简聚焦：仅保留标题区与输入框） -->
        <div v-else-if="!chatStore.hasMessages" class="welcome-stage">
          <div class="welcome-center-stack">
            <section class="welcome-hero">
              <WarpHeadline text="南通公安智能体" />
              <p class="welcome-hero-subtitle">
                集成深度研判、人员档案查询、法律法规检索与警务文书辅写的一体化智能工作台
              </p>
            </section>

            <section class="welcome-composer-wrap">
              <ComposerBox
                ref="welcomeComposerRef"
                v-model="currentInput"
                :quoted-texts="quotedTexts"
                variant="hero"
                :uploaded-files="chatStore.uploadedFiles"
                :selected-skills="selectedSkills"
                :skill-suggestions="skillSuggestions"
                :skill-suggest-visible="skillSuggestVisible"
                :skill-suggest-loading="skillSuggestLoading"
                :skill-mention-query="skillMentionQuery"
                :selected-warehouse="selectedWarehouse"
                :warehouses="warehouses"
                :model-list="modelList"
                :model-list-loading="modelListLoading"
                :selected-model-label="selectedModelLabel"
                :is-streaming="chatStore.isStreaming"
                :is-typing="chatStore.isTyping"
                :show-stop-icon="showStopIcon"
                :is-recording="isRecording"
                :is-transcription-connecting="isTranscriptionConnecting"
                @send="sendCurrentMessage"
                @remove-quote="removeQuote"
                @stop="chatStore.stopStreaming()"
                @upload-click="handleFileUpload"
                @remove-file="removeFile"
                @retry-file="retryUploadFile"
                @open-skill-picker="handleOpenSkillPicker"
                @select-skill="applySelectedSkill"
                @remove-skill="removeSelectedSkill"
                @select-warehouse="selectKnowledgeWarehouse"
                @select-model="selectAnswerModel"
                @toggle-voice="handleToggleVoice"
                @paste="handleInputPaste"
              />
              <div class="footer-support">{{ supportCredit }}</div>
            </section>
          </div>
        </div>

        <!-- 对话消息舞台 -->
        <div v-else class="chat-stage">
          <Teleport to="body">
            <ConversationToc
              v-show="userMessages.length > 0"
              :messages="userMessages"
              :active-id="activeMessageId"
              @scroll-to="scrollToMessage"
            />
          </Teleport>

          <el-scrollbar
            ref="chatContainer"
            class="chat-scrollbar"
            @wheel="handleChatWheel"
            @touchstart="handleChatTouchStart"
            @touchmove="handleChatTouchMove"
          >
            <div ref="messagesAreaRef" class="chat-container">
              <div
                v-for="msg in chatStore.messages"
                :id="`msg-${msg.id}`"
                :key="msg.id"
                :data-message-id="msg.id"
                class="message-wrapper"
                :class="msg.role === 'user' ? 'user-message user-msg' : 'ai-message ai-msg'"
              >
                <!-- 用户消息 -->
                <template v-if="msg.role === 'user'">
                  <div class="user-msg-column">
                    <div
                      class="msg-bubble"
                      :class="{
                        'is-collapsible': overflowUserMsgIds.has(msg.id),
                        'is-collapsed':
                          overflowUserMsgIds.has(msg.id) && !expandedUserMsgIds.has(msg.id),
                      }"
                    >
                      <div
                        :ref="(el) => setUserBubbleContentRef(msg.id, el)"
                        class="user-bubble-content"
                      >
                        <SmartMessageRenderer
                          :message="msg"
                          :is-streaming="false"
                          @expand-change="handleExpandChange"
                          @send-message="handleQuickStart"
                        />
                      </div>
                      <button
                        v-if="overflowUserMsgIds.has(msg.id)"
                        type="button"
                        class="user-bubble-toggle"
                        @click="toggleUserBubbleExpand(msg.id)"
                      >
                        <span>{{ expandedUserMsgIds.has(msg.id) ? '收起' : '展开全部' }}</span>
                        <el-icon
                          class="user-bubble-toggle__icon"
                          :class="{ 'is-expanded': expandedUserMsgIds.has(msg.id) }"
                        >
                          <ArrowDown />
                        </el-icon>
                      </button>
                    </div>
                    <div class="user-msg-meta">
                      <span class="msg-timestamp">{{ formatUserMessageTime(msg.timestamp) }}</span>
                      <button
                        type="button"
                        class="msg-mini-action symboolic-action"
                        :class="{ 'is-copied': copiedMessageIds.has(msg.id) }"
                        :aria-label="copiedMessageIds.has(msg.id) ? '已复制' : '复制内容'"
                        @click="copyMessage(msg)"
                      >
                        <span
                          class="copy-icon-morph"
                          :class="{ 'is-copied': copiedMessageIds.has(msg.id) }"
                        >
                          <svg
                            class="copy-icon-morph__copy"
                            viewBox="0 0 24 24"
                            fill="none"
                            aria-hidden="true"
                          >
                            <rect
                              x="4.2"
                              y="8.2"
                              width="11.4"
                              height="11.4"
                              rx="3"
                              stroke="currentColor"
                              stroke-width="1.8"
                            />
                            <path
                              d="M8.4 8.2V7a2.8 2.8 0 0 1 2.8-2.8h5.8A2.8 2.8 0 0 1 19.8 7v5.8a2.8 2.8 0 0 1-2.8 2.8h-1.4"
                              stroke="currentColor"
                              stroke-width="1.8"
                              stroke-linecap="round"
                              stroke-linejoin="round"
                            />
                          </svg>
                          <svg
                            class="copy-icon-morph__check"
                            viewBox="0 0 24 24"
                            fill="none"
                            aria-hidden="true"
                          >
                            <path
                              d="M5 12.5l4.5 4.5L19 7.5"
                              stroke="currentColor"
                              stroke-width="2.2"
                              stroke-linecap="round"
                              stroke-linejoin="round"
                            />
                          </svg>
                        </span>
                        <span class="symboolic-tip">
                          {{ copiedMessageIds.has(msg.id) ? '已复制' : '复制内容' }}
                        </span>
                      </button>
                    </div>
                  </div>
                </template>

                <!-- AI 助手消息 -->
                <template v-else>
                  <div class="ai-avatar-badge" aria-hidden="true">
                    <img :src="assistantAvatarIcon" alt="智能体" class="ai-avatar-img" />
                  </div>

                  <div class="ai-msg-column">
                    <div class="msg-body-wrapper">
                      <SmartMessageRenderer
                        :message="msg"
                        :is-streaming="
                          (chatStore.isStreaming || chatStore.isTyping) &&
                          isLastAssistantMessage(msg)
                        "
                        @send-message="handleQuickStart"
                      />
                      <div v-if="msg.stopped" class="msg-stop-note" role="status">
                        {{ hasMessageRenderableContent(msg) ? '已停止生成' : '已停止生成，未生成内容' }}
                      </div>
                    </div>

                    <!-- AI 消息操作栏（纯图标按钮 + 耗时） -->
                    <div
                      v-if="
                        hasMessageRenderableContent(msg) &&
                        (!(chatStore.isStreaming || chatStore.isTyping) ||
                          !isLastAssistantMessage(msg))
                      "
                      class="msg-action-shelf"
                    >
                      <button
                        type="button"
                        class="shelf-btn symboolic-action tip-left"
                        :class="{ 'is-copied': copiedMessageIds.has(msg.id) }"
                        :aria-label="copiedMessageIds.has(msg.id) ? '已复制' : '复制'"
                        @click="copyMessage(msg)"
                      >
                        <span
                          class="copy-icon-morph"
                          :class="{ 'is-copied': copiedMessageIds.has(msg.id) }"
                        >
                          <svg
                            class="copy-icon-morph__copy"
                            viewBox="0 0 24 24"
                            fill="none"
                            aria-hidden="true"
                          >
                            <rect
                              x="4.2"
                              y="8.2"
                              width="11.4"
                              height="11.4"
                              rx="3"
                              stroke="currentColor"
                              stroke-width="1.8"
                            />
                            <path
                              d="M8.4 8.2V7a2.8 2.8 0 0 1 2.8-2.8h5.8A2.8 2.8 0 0 1 19.8 7v5.8a2.8 2.8 0 0 1-2.8 2.8h-1.4"
                              stroke="currentColor"
                              stroke-width="1.8"
                              stroke-linecap="round"
                              stroke-linejoin="round"
                            />
                          </svg>
                          <svg
                            class="copy-icon-morph__check"
                            viewBox="0 0 24 24"
                            fill="none"
                            aria-hidden="true"
                          >
                            <path
                              d="M5 12.5l4.5 4.5L19 7.5"
                              stroke="currentColor"
                              stroke-width="2.2"
                              stroke-linecap="round"
                              stroke-linejoin="round"
                            />
                          </svg>
                        </span>
                        <span class="symboolic-tip">
                          {{ copiedMessageIds.has(msg.id) ? '已复制' : '复制' }}
                        </span>
                      </button>
                      <button
                        type="button"
                        class="shelf-btn symboolic-action"
                        aria-label="重新回答"
                        @click="regenerateResponse(msg)"
                      >
                        <svg
                          class="shelf-btn__svg"
                          viewBox="0 0 24 24"
                          fill="none"
                          aria-hidden="true"
                        >
                          <path
                            d="M19.3 13.6A7.5 7.5 0 1 1 17.6 7"
                            stroke="currentColor"
                            stroke-width="1.8"
                            stroke-linecap="round"
                          />
                          <path
                            d="M18.3 4.3L17.8 7.2L14.9 6.8"
                            stroke="currentColor"
                            stroke-width="1.8"
                            stroke-linecap="round"
                            stroke-linejoin="round"
                          />
                        </svg>
                        <span class="symboolic-tip">重新回答</span>
                      </button>
                      <button
                        v-if="msg.content?.trim()"
                        type="button"
                        class="shelf-btn symboolic-action"
                        :class="{ 'is-reading': readingMessageId === msg.id }"
                        :aria-label="readingMessageId === msg.id ? '停止朗读' : '朗读回复'"
                        @click="toggleMessageReading(msg, $event)"
                      >
                        <component
                          :is="readingMessageId === msg.id ? CircleClose : Headset"
                          class="shelf-btn__svg"
                          aria-hidden="true"
                        />
                        <span class="symboolic-tip">
                          {{ readingMessageId === msg.id ? '停止朗读' : '朗读回复' }}
                        </span>
                      </button>
                      <span v-if="getMessageDurationLabel(msg)" class="msg-duration-tag">
                        用时 {{ getMessageDurationLabel(msg) }}
                      </span>
                    </div>
                  </div>
                </template>
              </div>
            </div>
          </el-scrollbar>

          <!-- 底部浮动输入底座 -->
          <div class="bottom-composer-dock">
            <Transition name="scroll-btn-pop" @before-leave="dismissActionTooltip">
              <div v-if="showScrollToBottomButton" class="scroll-to-bottom-action">
                <button
                  type="button"
                  class="scroll-to-bottom-btn symboolic-action"
                  aria-label="回到底部"
                  @click="handleScrollToBottomClick"
                >
                  <el-icon aria-hidden="true"><ArrowDown /></el-icon>
                  <span class="symboolic-tip">回到底部</span>
                </button>
              </div>
            </Transition>
            <div class="bottom-composer-inner">
              <ComposerBox
                ref="dockComposerRef"
                v-model="currentInput"
                :quoted-texts="quotedTexts"
                variant="dock"
                :uploaded-files="chatStore.uploadedFiles"
                :selected-skills="selectedSkills"
                :skill-suggestions="skillSuggestions"
                :skill-suggest-visible="skillSuggestVisible"
                :skill-suggest-loading="skillSuggestLoading"
                :skill-mention-query="skillMentionQuery"
                :selected-warehouse="selectedWarehouse"
                :warehouses="warehouses"
                :model-list="modelList"
                :model-list-loading="modelListLoading"
                :selected-model-label="selectedModelLabel"
                :is-streaming="chatStore.isStreaming"
                :is-typing="chatStore.isTyping"
                :show-stop-icon="showStopIcon"
                :is-recording="isRecording"
                :is-transcription-connecting="isTranscriptionConnecting"
                @send="sendCurrentMessage"
                @remove-quote="removeQuote"
                @stop="chatStore.stopStreaming()"
                @upload-click="handleFileUpload"
                @remove-file="removeFile"
                @retry-file="retryUploadFile"
                @open-skill-picker="handleOpenSkillPicker"
                @select-skill="applySelectedSkill"
                @remove-skill="removeSelectedSkill"
                @select-warehouse="selectKnowledgeWarehouse"
                @select-model="selectAnswerModel"
                @toggle-voice="handleToggleVoice"
                @paste="handleInputPaste"
              />
              <div class="footer-support">{{ supportCredit }}</div>
            </div>
          </div>
        </div>
      </div>

      <!-- 右侧挤压式附件中心抽屉 -->
      <AppendixHistoryPanel
        ref="appendixHistoryPanelRef"
        v-model:visible="attachmentDialogVisible"
        mode="drawer"
        @quote="handleQuoteAppendix"
      />

      <!-- 隐藏文件选择器 -->
      <input
        ref="fileInput"
        type="file"
        multiple
        hidden
        accept=".pdf,.doc,.docx,.xls,.xlsx,.csv,.txt,.md,.png,.jpg,.jpeg,.webp,.gif,.mp4,.mp3,.wav"
        @change="onFileSelected"
      />
    </main>

    <AnswerSelectionMenu v-if="messagesAreaRef" :container="messagesAreaRef" @action="handleAnswerSelection" />

    <!-- 敏感词警告弹窗 -->
    <SensitiveWordDialog
      :visible="chatStore.sensitiveWarning.visible"
      :message="chatStore.sensitiveWarning.message"
      :keywords="chatStore.sensitiveWarning.keywords"
      @close="chatStore.sensitiveWarning.visible = false"
    />

    <!-- 系统设置弹窗 -->
    <SystemSettingsDialog v-model:visible="settingsVisible" />
  </div>
</template>

<script setup lang="ts">
import { computed, nextTick, onMounted, onUnmounted, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { ElIcon, ElMessage, ElScrollbar } from 'element-plus'
import { ArrowDown, ArrowLeft, CircleClose, Headset, Menu } from '@element-plus/icons-vue'
import { useChatStore } from '@/stores/chat'
import { useSidebarStore } from '@/stores/sidebar'
import { useScrollManager } from '@/composables/useScrollManager'
import { useRealtimeTranscription } from '@/composables/useRealtimeTranscription'
import { useTTS } from '@/composables/useTTS'
import { preloadSkillsCache, searchCachedSkills, type SkillApiItem } from '@/api/skillsMarket'
import { getModelList, type ModelConfig } from '@/api/modelManagement'
import { listWarehouses, type KnowledgeWarehouse } from '@/api/knowledge'
import { clearAuth, getCurrentAccount, getStoredUserProfile, isAdminAccount } from '@/utils/auth'
import { ADMIN_PREVIEW_ENABLED } from '@/utils/adminPreview'
import type { HistoryItem, Message, NavItem } from '@/types/chat'
import GroupedSidebarNav from '@/components/layout/GroupedSidebarNav.vue'
import WarpHeadline from '@/components/chat/WarpHeadline.vue'
import ComposerBox, { type ComposerSkillItem } from '@/components/chat/ComposerBox.vue'
import SmartMessageRenderer from '@/components/chat/SmartMessageRenderer.vue'
import AnswerSelectionMenu from '@/components/chat/AnswerSelectionMenu.vue'
import { copyText } from '@/utils/copyText'
import { dismissActionTooltip } from '@/utils/actionTooltip'
import { getAnswerSpeechText, splitSpeechText } from '@/utils/ttsText'
import { startDesktopPetLink } from '@/utils/desktopPetBridge'
import KnowledgeBaseView from '@/views/KnowledgeBaseView.vue'
import SkillMarketView from '@/views/SkillMarketView.vue'
import ConversationToc from '@/components/chat/ConversationToc.vue'
import AppendixHistoryPanel from '@/components/chat/AppendixHistoryPanel.vue'
import SensitiveWordDialog from '@/components/chat/SensitiveWordDialog.vue'
import SystemSettingsDialog from '@/components/settings/SystemSettingsDialog.vue'
import assistantAvatarIcon from '@/assets/icons/chat/icon-chat-assistant1.png'

const chatStore = useChatStore()
const sidebarStore = useSidebarStore()
const router = useRouter()
const route = useRoute()
const isSkillMarket = computed(() => route.path === '/skill-market')
const supportCredit =
  '技术支撑：中国电信集团江苏省电信公司、南京浩树科技有限公司，联系人：杨汝乾 联系方式：13951626907'

const {
  isUserScrolling,
  isAtBottom,
  checkIsAtBottom,
  bindContainer,
  unbindContainer,
  startResizeObserver,
  handleScroll,
  smartScrollToBottom,
  pauseAutoScroll,
  scrollToBottom,
  scrollToBottomSmooth,
} = useScrollManager()

const {
  isConnecting: isTranscriptionConnecting,
  isConnected: isTranscriptionConnected,
  isRecording,
  start: startTranscription,
  stop: stopTranscription,
  disconnect: disconnectTranscription,
} = useRealtimeTranscription()

const { readingMessageId, speak, stop: stopReading } = useTTS()

// 用户资料与权限状态
const userProfile = computed(() => getStoredUserProfile())
const userDisplayName = computed(() => userProfile.value?.name || '张警官')
const userDepartment = computed(
  () => userProfile.value?.department || userProfile.value?.company || '刑侦支队',
)
const showAdminManagement = computed(() => ADMIN_PREVIEW_ENABLED || isAdminAccount())
const showKnowledgeBaseEntry = computed(() => getCurrentAccount() === 'test')

// 核心 DOM / 组件引用
const sidebarNavRef = ref<InstanceType<typeof GroupedSidebarNav> | null>(null)
const welcomeComposerRef = ref<InstanceType<typeof ComposerBox> | null>(null)
const dockComposerRef = ref<InstanceType<typeof ComposerBox> | null>(null)
const chatContainer = ref<InstanceType<typeof ElScrollbar> | null>(null)
const messagesAreaRef = ref<HTMLDivElement | null>(null)
const fileInput = ref<HTMLInputElement | null>(null)
const appendixHistoryPanelRef = ref<InstanceType<typeof AppendixHistoryPanel> | null>(null)

// 视图与对话框状态
const mobileDrawerOpen = ref(false)
const showKnowledgeBase = ref(false)
const attachmentDialogVisible = ref(false)
const settingsVisible = ref(false)
const activeMessageId = ref<string | null>(null)
const isChatScrollable = ref(false)
const chatScrollBottomDistance = ref(0)
const copiedMessageIds = ref<Set<string>>(new Set())
const overflowUserMsgIds = ref<Set<string>>(new Set())
const expandedUserMsgIds = ref<Set<string>>(new Set())
const userBubbleContentRefs = new Map<string, HTMLElement>()
const copiedTimers = new Map<string, number>()
let measureBubblesRAF: number | null = null

// 输入、技能与语音状态
const currentInput = ref('')
const quotedTexts = ref<string[]>([])
let transcriptionPrefix = ''
let lastTranscriptionInput = ''

const selectedSkills = ref<ComposerSkillItem[]>([])
const skillSuggestions = ref<ComposerSkillItem[]>([])
const skillSuggestVisible = ref(false)
const skillSuggestLoading = ref(false)
const skillMentionQuery = ref('')
let skillSearchTimer: number | null = null
let skillSearchRequestId = 0

// 模型与知识库状态
const modelListLoading = ref(false)
const modelList = ref<ModelConfig[]>([])
const selectedModelName = ref('')
const SELECTED_MODEL_STORAGE_KEY = 'chat:selected_model_name'

const warehouses = ref<KnowledgeWarehouse[]>([])
const selectedWarehouse = ref<KnowledgeWarehouse | null>(null)

// 停止按钮延迟显示，防止短流闪烁
const showStopIcon = ref(false)
let stopIconTimer: number | null = null
watch(
  () => chatStore.isStreaming,
  (val) => {
    if (val) {
      if (stopIconTimer !== null) {
        window.clearTimeout(stopIconTimer)
        stopIconTimer = null
      }
      showStopIcon.value = true
    } else {
      stopIconTimer = window.setTimeout(() => {
        showStopIcon.value = false
        stopIconTimer = null
      }, 280)
    }
  },
)

const userMessages = computed(() => chatStore.messages.filter((msg) => msg.role === 'user'))

const selectedModelLabel = computed(
  () => selectedModelName.value || modelList.value[0]?.name || '默认模型',
)

const showScrollToBottomButton = computed(
  () =>
    !isSkillMarket.value &&
    !showKnowledgeBase.value &&
    chatStore.hasMessages &&
    isChatScrollable.value &&
    chatScrollBottomDistance.value > 72,
)

const activeComposerRef = computed(() =>
  chatStore.hasMessages ? dockComposerRef.value : welcomeComposerRef.value,
)

// 模型读写与选择
const readStoredModelName = () => localStorage.getItem(SELECTED_MODEL_STORAGE_KEY) || ''
const writeStoredModelName = (name: string) => {
  if (name) {
    localStorage.setItem(SELECTED_MODEL_STORAGE_KEY, name)
  } else {
    localStorage.removeItem(SELECTED_MODEL_STORAGE_KEY)
  }
}

const resolveSelectedModelName = () => {
  const stored = readStoredModelName()
  if (stored && (modelList.value.length === 0 || modelList.value.some((m) => m.name === stored))) {
    if (selectedModelName.value !== stored) {
      selectedModelName.value = stored
    }
    return stored
  }
  if (selectedModelName.value) return selectedModelName.value
  const first = modelList.value[0]?.name || ''
  if (first) {
    selectedModelName.value = first
    writeStoredModelName(first)
  }
  return first
}

const loadAnswerModels = async () => {
  modelListLoading.value = true
  try {
    const models = await getModelList(isAdminAccount())
    modelList.value = models.filter((m) => Boolean(m.name))
    const stored = readStoredModelName()
    if (stored && modelList.value.some((m) => m.name === stored)) {
      selectedModelName.value = stored
    } else if (modelList.value.length > 0) {
      selectedModelName.value = modelList.value[0].name
      writeStoredModelName(selectedModelName.value)
    }
  } catch {
    modelList.value = []
  } finally {
    modelListLoading.value = false
  }
}

const selectAnswerModel = (modelName: string) => {
  selectedModelName.value = modelName
  writeStoredModelName(modelName)
}

const loadWarehouses = async () => {
  try {
    const response = await listWarehouses(getCurrentAccount())
    warehouses.value = response?.items || []
  } catch {
    warehouses.value = []
  }
}

const selectKnowledgeWarehouse = (warehouse: KnowledgeWarehouse | null) => {
  selectedWarehouse.value = warehouse
}

// @ 技能提及匹配与管理
const mapSkillItem = (item: SkillApiItem): ComposerSkillItem => ({
  name: item.name,
  description: item.description,
  category: item.category,
})

const getActiveSkillMention = (content: string) => {
  const match = content.match(/(^|\s)@([^\s@]*)$/)
  if (!match || match.index === undefined) return null
  const leading = match[1] || ''
  return {
    start: match.index + leading.length,
    end: content.length,
    query: match[2] || '',
  }
}

const removeActiveSkillMention = () => {
  const mention = getActiveSkillMention(currentInput.value)
  if (!mention) return
  const before = currentInput.value.slice(0, mention.start)
  const after = currentInput.value.slice(mention.end)
  currentInput.value = `${before}${after}`.replace(/[ \t]{2,}/g, ' ')
}

const applySelectedSkill = (skill: ComposerSkillItem) => {
  if (!selectedSkills.value.some((s) => s.name === skill.name)) {
    selectedSkills.value.push({ ...skill })
  }
  removeActiveSkillMention()
  skillSuggestVisible.value = false
  skillMentionQuery.value = ''
  nextTick(() => activeComposerRef.value?.focus())
}

const removeSelectedSkill = (skillName: string) => {
  selectedSkills.value = selectedSkills.value.filter((s) => s.name !== skillName)
}

const loadSkillSuggestions = async (query: string) => {
  const requestId = ++skillSearchRequestId
  skillSuggestLoading.value = true
  try {
    const list = await searchCachedSkills(query)
    if (requestId !== skillSearchRequestId) return
    const nextList = list.map(mapSkillItem)
    skillSuggestions.value = nextList
    skillSuggestVisible.value = !!getActiveSkillMention(currentInput.value)
    if (query) {
      const exactMatch = nextList.find((s) => s.name === query)
      if (exactMatch) applySelectedSkill(exactMatch)
    }
  } catch {
    if (requestId === skillSearchRequestId) {
      skillSuggestions.value = []
    }
  } finally {
    if (requestId === skillSearchRequestId) {
      skillSuggestLoading.value = false
    }
  }
}

const scheduleSkillSuggestionSearch = (query: string) => {
  if (skillSearchTimer !== null) {
    window.clearTimeout(skillSearchTimer)
  }
  skillSearchTimer = window.setTimeout(() => {
    void loadSkillSuggestions(query)
  }, 120)
}

const syncSkillMentionState = (value: string) => {
  const mention = getActiveSkillMention(value)
  if (!mention) {
    skillSuggestVisible.value = false
    skillMentionQuery.value = ''
    return
  }
  skillMentionQuery.value = mention.query
  skillSuggestVisible.value = true
  scheduleSkillSuggestionSearch(mention.query)
}

const handleOpenSkillPicker = () => {
  if (!getActiveSkillMention(currentInput.value)) {
    const trimmedEnd = currentInput.value.length > 0 && !/\s$/.test(currentInput.value)
    currentInput.value = `${currentInput.value}${trimmedEnd ? ' ' : ''}@`
  }
  nextTick(() => activeComposerRef.value?.focus())
}

const buildSkillApiContent = (content: string, skills: ComposerSkillItem[]) => {
  if (skills.length === 0) return content
  return `${skills.map((s) => `@${s.name}`).join(' ')} ${content}`
}

watch(currentInput, (newVal) => {
  syncSkillMentionState(newVal)
  if (
    (isRecording.value || isTranscriptionConnecting.value || isTranscriptionConnected.value) &&
    newVal !== lastTranscriptionInput
  ) {
    disconnectTranscription()
  }
})

// 语音实时转写
const handleToggleVoice = async () => {
  if (isRecording.value) {
    stopTranscription()
    return
  }
  stopReading()
  transcriptionPrefix = currentInput.value
  lastTranscriptionInput = currentInput.value
  await startTranscription({}, (result) => {
    const nextInput = `${transcriptionPrefix}${result.text}`
    lastTranscriptionInput = nextInput
    currentInput.value = nextInput
  })
}

// 文件上传与剪贴板粘贴
const handleFileUpload = () => {
  fileInput.value?.click()
}

const uploadFiles = async (files: File[]) => {
  if (files.length === 0) return
  await Promise.all(files.map((file) => chatStore.uploadFile(file)))
}

const onFileSelected = async (event: Event) => {
  const target = event.target as HTMLInputElement
  const files = target.files
  if (files && files.length > 0) {
    await uploadFiles(Array.from(files))
  }
  target.value = ''
}

const getExtensionFromMime = (type: string) => {
  const mimeMap: Record<string, string> = {
    'image/png': '.png',
    'image/jpeg': '.jpg',
    'image/gif': '.gif',
    'image/webp': '.webp',
    'application/pdf': '.pdf',
    'text/plain': '.txt',
    'text/markdown': '.md',
    'text/csv': '.csv',
  }
  return mimeMap[type] || ''
}

const normalizePastedFile = (file: File, index: number) => {
  if (file.name && file.name.trim()) return file
  const ext = getExtensionFromMime(file.type) || '.png'
  return new File([file], `pasted-file-${Date.now()}-${index + 1}${ext}`, {
    type: file.type,
    lastModified: file.lastModified,
  })
}

const handleInputPaste = async (event: ClipboardEvent) => {
  const items = Array.from(event.clipboardData?.items || [])
  const pastedFiles = items
    .filter((item) => item.kind === 'file')
    .map((item) => item.getAsFile())
    .filter((file): file is File => Boolean(file))
    .map(normalizePastedFile)
  if (pastedFiles.length === 0) return
  event.preventDefault()
  await uploadFiles(pastedFiles)
}

const removeFile = (filename: string) => {
  chatStore.removeFile(filename)
}

const retryUploadFile = async (filename: string) => {
  await chatStore.retryUploadFile(filename)
}

const handleQuoteAppendix = (item: { file_id: string; file_name: string; file_url: string }) => {
  chatStore.addReferencedFile({
    file_id: item.file_id,
    file_name: item.file_name,
    file_url: item.file_url,
  })
}

// 发送消息与快捷问题
const refreshAppendixHistory = async () => {
  try {
    await appendixHistoryPanelRef.value?.loadAppendixList(1)
  } catch {
    // ignore background drawer refresh error
  }
}

const sendCurrentMessage = async () => {
  if (chatStore.isStreaming || chatStore.isTyping) {
    ElMessage.info('当前回答进行中，请先点击停止按钮')
    return
  }

  if (isRecording.value || isTranscriptionConnecting.value || isTranscriptionConnected.value) {
    disconnectTranscription()
  }

  const message = [
    currentInput.value.trim(),
    ...quotedTexts.value.map((quote) => quote.split(/\r?\n/).map((line) => `> ${line}`).join('\n')),
  ].filter(Boolean).join('\n\n')
  if (!message) {
    activeComposerRef.value?.triggerShake()
    return
  }

  const skillsForMessage = selectedSkills.value.map((s) => ({ ...s }))
  const apiMessage = buildSkillApiContent(message, skillsForMessage)
  const sentWarehouse = selectedWarehouse.value

  showKnowledgeBase.value = false
  currentInput.value = ''
  quotedTexts.value = []
  selectedSkills.value = []
  skillSuggestVisible.value = false
  skillMentionQuery.value = ''

  await nextTick()
  const wrapRef = chatContainer.value?.wrapRef
  scrollToBottom(wrapRef)

  await chatStore.sendMessage(
    message,
    () => {
      smartScrollToBottom(chatContainer.value?.wrapRef)
    },
    {
      apiContent: apiMessage,
      skills: skillsForMessage,
      skill: skillsForMessage[0],
      modelName: resolveSelectedModelName() || null,
      warehouse: sentWarehouse
        ? { warehouse_id: sentWarehouse.warehouse_id, warehouse_name: sentWarehouse.warehouse_name }
        : undefined,
    },
  )

  await refreshAppendixHistory()
  await nextTick()
  smartScrollToBottom(chatContainer.value?.wrapRef)
}

const handleQuickStart = async (question: string) => {
  if (chatStore.isStreaming || chatStore.isTyping) {
    ElMessage.info('当前回答进行中，请先停止生成')
    return
  }
  showKnowledgeBase.value = false
  await chatStore.sendMessage(
    question,
    () => {
      smartScrollToBottom(chatContainer.value?.wrapRef)
    },
    {
      modelName: resolveSelectedModelName() || null,
    },
  )
  await nextTick()
  smartScrollToBottom(chatContainer.value?.wrapRef)
}

// 消息反馈、复制与重新生成
const formatUserMessageTime = (timestamp: number) => {
  const date = new Date(timestamp)
  if (Number.isNaN(date.getTime())) return ''
  const hours = String(date.getHours()).padStart(2, '0')
  const minutes = String(date.getMinutes()).padStart(2, '0')
  return `${hours}:${minutes}`
}

const formatResponseDuration = (durationMs?: number): string => {
  if (typeof durationMs !== 'number' || !Number.isFinite(durationMs) || durationMs <= 0) {
    return ''
  }
  const totalSeconds = durationMs / 1000
  if (totalSeconds < 60) {
    return `${totalSeconds.toFixed(1)}s`
  }
  const mins = Math.floor(totalSeconds / 60)
  const secs = (totalSeconds % 60).toFixed(1)
  return `${mins}m ${secs}s`
}

const getMessageDurationLabel = (msg: Message): string => {
  if (typeof msg.durationMs === 'number' && msg.durationMs > 0) {
    return formatResponseDuration(msg.durationMs)
  }
  if (!msg.timestamp) return ''
  let maxBlockTs = 0
  msg.thinkingBlocks?.forEach((b) => {
    if (b.timestamp && b.timestamp > maxBlockTs) maxBlockTs = b.timestamp
  })
  msg.processTextBlocks?.forEach((b) => {
    if (b.timestamp && b.timestamp > maxBlockTs) maxBlockTs = b.timestamp
  })
  msg.toolCallGroups?.forEach((g) => {
    if (g.toolCall.timestamp && g.toolCall.timestamp > maxBlockTs) maxBlockTs = g.toolCall.timestamp
    if (g.toolResult?.timestamp && g.toolResult.timestamp > maxBlockTs) {
      maxBlockTs = g.toolResult.timestamp
    }
  })
  if (maxBlockTs > msg.timestamp + 100) {
    return formatResponseDuration(maxBlockTs - msg.timestamp)
  }
  return ''
}

const lastAssistantId = computed(() => {
  const messages = chatStore.messages
  for (let index = messages.length - 1; index >= 0; index--) {
    const message = messages[index]
    if (message?.role === 'assistant') return message.id
  }
  return null
})

const isLastAssistantMessage = (msg: Message): boolean => lastAssistantId.value === msg.id

const hasMessageRenderableContent = (msg: Message): boolean =>
  Boolean(
    msg.content ||
    msg.thinkingBlocks?.length ||
    msg.toolCallGroups?.length ||
    msg.processTextBlocks?.length ||
    msg.contentBlocks?.some((b) => b.type !== 'text'),
  )

const USER_BUBBLE_COLLAPSE_THRESHOLD = 142

const measureUserBubbles = () => {
  const nextOverflow = new Set<string>()
  userBubbleContentRefs.forEach((el, msgId) => {
    if (el.scrollHeight > USER_BUBBLE_COLLAPSE_THRESHOLD) {
      nextOverflow.add(msgId)
    }
  })
  overflowUserMsgIds.value = nextOverflow
}

const scheduleMeasureUserBubbles = () => {
  if (typeof window === 'undefined' || measureBubblesRAF !== null) return
  measureBubblesRAF = window.requestAnimationFrame(() => {
    measureBubblesRAF = null
    measureUserBubbles()
  })
}

const setUserBubbleContentRef = (msgId: string, el: unknown) => {
  if (el instanceof HTMLElement) {
    const prev = userBubbleContentRefs.get(msgId)
    userBubbleContentRefs.set(msgId, el)
    if (prev !== el) {
      scheduleMeasureUserBubbles()
    }
  } else {
    userBubbleContentRefs.delete(msgId)
  }
}

const toggleUserBubbleExpand = (msgId: string) => {
  const next = new Set(expandedUserMsgIds.value)
  if (next.has(msgId)) {
    next.delete(msgId)
  } else {
    next.add(msgId)
  }
  expandedUserMsgIds.value = next
}

const markMessageCopied = (msgId: string) => {
  const prevTimer = copiedTimers.get(msgId)
  if (prevTimer !== undefined) {
    window.clearTimeout(prevTimer)
  }
  const next = new Set(copiedMessageIds.value)
  next.add(msgId)
  copiedMessageIds.value = next
  const timer = window.setTimeout(() => {
    copiedTimers.delete(msgId)
    const updated = new Set(copiedMessageIds.value)
    updated.delete(msgId)
    copiedMessageIds.value = updated
  }, 1800)
  copiedTimers.set(msgId, timer)
}

const copyMessage = async (msg: Message) => {
  const textToCopy = String(msg?.content || '')
  try {
    await copyText(textToCopy)
    markMessageCopied(msg.id)
  } catch {
    ElMessage.error('当前浏览器无法复制，请手动选中内容复制')
  }
}

const readAnswerText = async (messageId: string, text: string) => {
  if (isRecording.value || isTranscriptionConnecting.value || isTranscriptionConnected.value) {
    ElMessage.info('请先结束语音转写')
    return
  }

  try {
    await speak(messageId, text)
  } catch (error) {
    ElMessage.error(error instanceof Error ? error.message : '朗读失败，请稍后重试')
  }
}

const toggleMessageReading = async (msg: Message, event: MouseEvent) => {
  if (readingMessageId.value === msg.id) {
    stopReading()
    return
  }

  const answer = (event.currentTarget as HTMLElement)
    .closest('.ai-msg-column')
    ?.querySelector<HTMLElement>('[data-tts-text]')
  const text = answer ? getAnswerSpeechText(answer) : ''
  if (!text) {
    ElMessage.info('这条回复没有可朗读的文本')
    return
  }

  await readAnswerText(msg.id, text)
}

const handleAnswerSelection = async (
  action: 'quote' | 'read' | 'copy',
  { text, messageId }: { text: string; messageId: string },
) => {
  if (action === 'quote') {
    quotedTexts.value = [...quotedTexts.value, text]
    await nextTick()
    const input = activeComposerRef.value?.textareaRef
    input?.focus()
    input?.setSelectionRange(input.value.length, input.value.length)
    return
  }

  if (action === 'read') {
    if (splitSpeechText(text).length) await readAnswerText(messageId, text)
    else ElMessage.info('选中的内容没有可朗读的文本')
    return
  }

  try {
    await copyText(text)
    ElMessage.success('已复制选中文字')
  } catch {
    ElMessage.error('当前浏览器无法复制，请手动选中内容复制')
  }
}

const removeQuote = (index: number) => {
  quotedTexts.value = quotedTexts.value.filter((_, quoteIndex) => quoteIndex !== index)
  activeComposerRef.value?.focus()
}

const regenerateResponse = async (msg: Message) => {
  if (msg.role !== 'assistant') return
  const messageIndex = chatStore.messages.findIndex((m) => m.id === msg.id)
  if (messageIndex === -1) return

  let userMessage: Message | null = null
  for (let i = messageIndex - 1; i >= 0; i--) {
    if (chatStore.messages[i].role === 'user') {
      userMessage = chatStore.messages[i]
      break
    }
  }
  if (!userMessage) return

  currentInput.value = userMessage.content
  quotedTexts.value = []
  selectedSkills.value = userMessage.skills?.length
    ? userMessage.skills.map((s) => ({ ...s }))
    : userMessage.skill
      ? [{ ...userMessage.skill }]
      : []
  await sendCurrentMessage()
}

// 滚动与目录定位管理
const updateChatScrollState = () => {
  const wrapRef = chatContainer.value?.wrapRef
  if (!wrapRef) {
    isChatScrollable.value = false
    chatScrollBottomDistance.value = 0
    return
  }
  const distance = wrapRef.scrollHeight - wrapRef.scrollTop - wrapRef.clientHeight
  isChatScrollable.value = wrapRef.scrollHeight - wrapRef.clientHeight > 24
  chatScrollBottomDistance.value = Math.max(0, distance)
}

let touchScrollStartY = 0
const handleChatWheel = (event: WheelEvent) => {
  if (event.deltaY < 0) {
    pauseAutoScroll()
  }
}
const handleChatTouchStart = (event: TouchEvent) => {
  touchScrollStartY = event.touches[0]?.clientY ?? 0
}
const handleChatTouchMove = (event: TouchEvent) => {
  const currentY = event.touches[0]?.clientY ?? 0
  if (currentY > touchScrollStartY) {
    pauseAutoScroll()
  }
  touchScrollStartY = currentY
}

const handleScrollToBottomClick = () => {
  const wrapRef = chatContainer.value?.wrapRef
  if (!wrapRef) return
  scrollToBottomSmooth(wrapRef)
}

const updateActiveMessageFromScroll = () => {
  const wrapRef = chatContainer.value?.wrapRef
  const messagesArea = messagesAreaRef.value
  if (!wrapRef || !messagesArea) return

  const userEls = Array.from(
    messagesArea.querySelectorAll<HTMLElement>('.message-wrapper.user-message'),
  )
  if (userEls.length === 0) return

  const containerRect = wrapRef.getBoundingClientRect()
  const anchorTop = containerRect.top + 80
  let currentId = userEls[0].id.startsWith('msg-') ? userEls[0].id.slice(4) : null

  for (const el of userEls) {
    const rect = el.getBoundingClientRect()
    if (rect.top <= anchorTop) {
      currentId = el.id.startsWith('msg-') ? el.id.slice(4) : currentId
    } else {
      break
    }
  }
  if (currentId) activeMessageId.value = currentId
}

let messageObserver: IntersectionObserver | null = null
const observeMessages = () => {
  if (!messageObserver) return
  messageObserver.disconnect()
  const els = messagesAreaRef.value?.querySelectorAll('.message-wrapper.user-message') || []
  els.forEach((el) => messageObserver?.observe(el))
}

const initMessageObserver = () => {
  if (typeof IntersectionObserver === 'undefined') return
  const rootEl = chatContainer.value?.wrapRef ?? null
  if (messageObserver) messageObserver.disconnect()
  messageObserver = new IntersectionObserver(
    (entries) => {
      for (const entry of entries) {
        if (entry.isIntersecting && entry.target.id.startsWith('msg-')) {
          activeMessageId.value = entry.target.id.slice(4)
        }
      }
    },
    { root: rootEl, threshold: 0.25 },
  )
  observeMessages()
}

const scrollToMessage = (id: string) => {
  const element = document.getElementById(`msg-${id}`)
  if (!element) return
  activeMessageId.value = id
  requestAnimationFrame(() => {
    element.scrollIntoView({ behavior: 'smooth', block: 'start' })
  })
}

const handleExpandChange = () => {
  const wrapRef = chatContainer.value?.wrapRef
  const shouldKeepBottom = checkIsAtBottom(wrapRef)
  requestAnimationFrame(() => {
    if (shouldKeepBottom) {
      smartScrollToBottom(wrapRef, true)
    }
    updateActiveMessageFromScroll()
  })
}

let boundWrapEl: HTMLElement | null = null
const onBoundScroll = () => {
  handleScroll(boundWrapEl)
  updateChatScrollState()
  updateActiveMessageFromScroll()
}

const detachScrollContainer = () => {
  if (boundWrapEl) {
    boundWrapEl.removeEventListener('scroll', onBoundScroll)
    boundWrapEl = null
  }
  unbindContainer()
  if (messageObserver) {
    messageObserver.disconnect()
    messageObserver = null
  }
}

watch(
  chatContainer,
  async (nextScrollbar) => {
    detachScrollContainer()
    await nextTick()
    const wrapRef = nextScrollbar?.wrapRef ?? null
    if (!wrapRef) {
      isChatScrollable.value = false
      return
    }
    boundWrapEl = wrapRef
    bindContainer(wrapRef)
    startResizeObserver()
    wrapRef.addEventListener('scroll', onBoundScroll, { passive: true })
    scrollToBottom(wrapRef)
    initMessageObserver()
    requestAnimationFrame(updateChatScrollState)
    requestAnimationFrame(updateActiveMessageFromScroll)
  },
  { flush: 'post' },
)

// 侧边栏动作回调
const handleNavClick = (item: NavItem) => {
  if (item.children?.length) {
    sidebarStore.toggleMenu(item.id)
    sidebarStore.setActiveSubMenu(null)
  } else {
    sidebarStore.setActiveSubMenu(null)
    sidebarStore.setActiveNav(item.id)
  }
}

const handleSubmenuClick = () => {
  sidebarStore.setActiveNav('submenu')
}

const handleNewChat = async () => {
  showKnowledgeBase.value = false
  if (isSkillMarket.value) await router.push('/')
  const created = await chatStore.createNewChat()
  if (!created) return
  currentInput.value = ''
  quotedTexts.value = []
  activeMessageId.value = null
  isUserScrolling.value = false
  isAtBottom.value = true
  isChatScrollable.value = false
  chatScrollBottomDistance.value = 0
  await nextTick()
  activeComposerRef.value?.focus()
}

const handleHistoryClick = async (history: HistoryItem) => {
  showKnowledgeBase.value = false
  try {
    if (isSkillMarket.value) await router.push('/')
    await chatStore.loadHistory(history)
    await nextTick()
    const wrapRef = chatContainer.value?.wrapRef
    scrollToBottom(wrapRef)
    observeMessages()
    requestAnimationFrame(updateChatScrollState)
    requestAnimationFrame(updateActiveMessageFromScroll)
  } catch {
    ElMessage.error('切换对话失败')
  }
}

const handleToggleAttachmentCenter = () => {
  attachmentDialogVisible.value = !attachmentDialogVisible.value
}

const handleOpenKnowledgeBase = async () => {
  stopReading()
  if (isSkillMarket.value) await router.push('/')
  showKnowledgeBase.value = true
}

const handleOpenSkillMarket = () => {
  stopReading()
  showKnowledgeBase.value = false
  attachmentDialogVisible.value = false
  void router.push('/skill-market')
}

const handleUseMarketSkill = async (skill: SkillApiItem) => {
  applySelectedSkill({
    name: skill.name,
    description: skill.description,
    category: skill.category,
  })
  await router.push('/')
  await nextTick()
  activeComposerRef.value?.focus()
}

const handleSystemSettings = () => {
  settingsVisible.value = true
}

const handleAdminManagement = () => {
  const mode = ADMIN_PREVIEW_ENABLED ? '&demo=1' : ''
  window.open(`${window.location.origin}/admin-management?section=usage${mode}`, '_blank')
}

const handleLogout = async () => {
  clearAuth()
  await router.replace('/login')
}

// 响应式与自动保存监听
let scrollMessageRAF: number | null = null

const handleResize = () => {
  nextTick(() => {
    requestAnimationFrame(updateChatScrollState)
    scheduleMeasureUserBubbles()
  })
}

watch(
  () => chatStore.messages.length,
  (newLength, oldLength) => {
    nextTick(() => {
      observeMessages()
      scheduleMeasureUserBubbles()
      const lastUser = userMessages.value[userMessages.value.length - 1]
      if (newLength > oldLength && lastUser) {
        activeMessageId.value = lastUser.id
      } else {
        updateActiveMessageFromScroll()
      }
      requestAnimationFrame(updateChatScrollState)
    })
  },
)

watch(
  () => chatStore.messages,
  (newMessages) => {
    if (newMessages.length > 0 && !chatStore.isStreaming) {
      if (scrollMessageRAF !== null) {
        window.cancelAnimationFrame(scrollMessageRAF)
      }
      scrollMessageRAF = window.requestAnimationFrame(() => {
        scrollMessageRAF = null
        requestAnimationFrame(updateChatScrollState)
        requestAnimationFrame(updateActiveMessageFromScroll)
      })
    }
  },
  { deep: true },
)

let activeStreamFallbackStart = 0

watch(
  () => chatStore.streamTick,
  () => {
    if (typeof ResizeObserver === 'undefined')
      smartScrollToBottom(chatContainer.value?.wrapRef, true)
  },
  { flush: 'post' },
)

watch(
  () => chatStore.isStreaming,
  (streaming, wasStreaming) => {
    if (streaming && !wasStreaming) {
      activeStreamFallbackStart = performance.now()
      return
    }
    if (!wasStreaming || streaming) return
    const lastAssistant = [...chatStore.messages].reverse().find((m) => m.role === 'assistant')
    if (lastAssistant && lastAssistant.durationMs == null && activeStreamFallbackStart > 0) {
      lastAssistant.durationMs = Math.max(
        100,
        Math.round(performance.now() - activeStreamFallbackStart),
      )
    }
    activeStreamFallbackStart = 0
    nextTick(() => {
      smartScrollToBottom(chatContainer.value?.wrapRef, true)
      window.setTimeout(() => requestAnimationFrame(updateChatScrollState), 120)
    })
  },
)

watch(
  () => chatStore.currentHistoryId,
  (newId, oldId) => {
    stopReading()
    if (oldId) {
      chatStore.tempInputs.set(oldId, { text: currentInput.value, quotes: quotedTexts.value })
    }
    if (newId) {
      const draft = chatStore.tempInputs.get(newId)
      currentInput.value = draft?.text ?? ''
      quotedTexts.value = draft?.quotes ?? []
    }
  },
)

const handleBeforeUnload = async () => {
  if (chatStore.messages.length > 0 && chatStore.currentHistoryId) {
    try {
      await chatStore.autoSaveConversation()
    } catch {
      // ignore unload error
    }
  }
}

onMounted(async () => {
  startDesktopPetLink()
  window.addEventListener('resize', handleResize)
  window.addEventListener('beforeunload', handleBeforeUnload)
  window.addEventListener('pagehide', stopReading)
  preloadSkillsCache().catch(() => undefined)
  loadAnswerModels()
  loadWarehouses()
  await chatStore.refreshHistoryList()
  chatStore.generateUser()
  if (import.meta.env.DEV && new URLSearchParams(window.location.search).has('markdown-demo')) {
    const { default: answer } = await import('../../tools/fixtures/markdown-demo.md?raw')
    const timestamp = Date.now()
    chatStore.messages = [
      { id: 'markdown-demo-question', role: 'user', content: '展示 Markdown 排版效果', timestamp },
      { id: 'markdown-demo-answer', role: 'assistant', content: answer, timestamp },
    ]
    chatStore.currentHistoryId = null
  }
  if (import.meta.env.DEV && new URLSearchParams(window.location.search).has('appendix-demo')) {
    attachmentDialogVisible.value = true
  }
  await nextTick()
  activeComposerRef.value?.focus()
})

onUnmounted(() => {
  window.removeEventListener('resize', handleResize)
  window.removeEventListener('beforeunload', handleBeforeUnload)
  window.removeEventListener('pagehide', stopReading)
  if (scrollMessageRAF !== null) {
    window.cancelAnimationFrame(scrollMessageRAF)
  }
  if (measureBubblesRAF !== null) {
    window.cancelAnimationFrame(measureBubblesRAF)
  }
  copiedTimers.forEach((timer) => window.clearTimeout(timer))
  copiedTimers.clear()
  if (stopIconTimer !== null) {
    window.clearTimeout(stopIconTimer)
  }
  if (skillSearchTimer !== null) {
    window.clearTimeout(skillSearchTimer)
  }
  detachScrollContainer()
  if (chatStore.messages.length > 0 && chatStore.currentHistoryId) {
    chatStore.autoSaveConversation().catch(() => undefined)
  }
})
</script>

<style scoped src="./styles/ChatView.css"></style>
