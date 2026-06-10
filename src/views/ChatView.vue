<script setup lang="ts">
import { ref, onMounted, onUnmounted, computed, nextTick, watch } from 'vue'
import { useRouter } from 'vue-router'
import { useChatStore } from '@/stores/chat'
import { useSidebarStore } from '@/stores/sidebar'
import { ElScrollbar, ElInput, ElButton, ElMessage, ElPopover } from 'element-plus'
import {
  ArrowRight,
  ArrowDown,
  ArrowLeft,
  Close,
  CopyDocument,
  Refresh,
  Check,
  Monitor,
  Setting,
  SwitchButton,
  User,
} from '@element-plus/icons-vue'
import type { HistoryItem, NavItem, NavChildItem, Message } from '@/types/chat'
import { getQbcCountList } from '@/api/functionApis'
import { preloadSkillsCache, searchCachedSkills, type SkillApiItem } from '@/api/skillsMarket'
import { getModelList, type ModelConfig } from '@/api/modelManagement'
import SmartMessageRenderer from '@/components/chat/SmartMessageRenderer.vue'
import GroupedSidebarNav from '@/components/layout/GroupedSidebarNav.vue'
import ConversationToc from '@/components/chat/ConversationToc.vue'
import AppendixHistoryPanel from '@/components/chat/AppendixHistoryPanel.vue'
import SensitiveWordDialog from '@/components/chat/SensitiveWordDialog.vue'
import SystemSettingsDialog from '@/components/settings/SystemSettingsDialog.vue'
import { useScrollManager } from '@/composables/useScrollManager'
import { useLongPress } from '@/composables/useLongPress'
import { clearAuth, getStoredUserProfile, isAdminAccount } from '@/utils/auth'
import { getFileIcon } from '@/utils/fileUtils'
import arrowBottomIcon from '@/assets/icons/chat/icon-chat-arrow-bottom.png'
import './styles/ChatView.css'

// Store
const chatStore = useChatStore()
const sidebarStore = useSidebarStore()
const router = useRouter()

// User menu
const userProfile = computed(() => getStoredUserProfile())
const userDisplayName = computed(() => userProfile.value?.name || 'Admin User')
const userDepartment = computed(
  () => userProfile.value?.department || userProfile.value?.company || '情报指挥中心',
)
const showAdminManagement = computed(() => isAdminAccount())
const userMenuVisible = ref(false)
const settingsVisible = ref(false)

const handleSystemSettings = () => {
  userMenuVisible.value = false
  settingsVisible.value = true
}

const handleAdminManagement = async () => {
  userMenuVisible.value = false
  const adminUrl = window.location.origin + '/admin-management'
  window.open(adminUrl, '_blank')
}

const handleLogout = async () => {
  userMenuVisible.value = false
  clearAuth()
  await router.replace('/login')
}

// Composables
const {
  isUserScrolling,
  isAtBottom,
  checkIsAtBottom,
  handleScroll,
  smartScrollToBottom,
  pauseAutoScroll,
  scrollToBottom,
} = useScrollManager()
const { isLongPressing, longPressId, handleLongPressStart, handleLongPressEnd, showDeleteConfirm } =
  useLongPress({
    delay: 800,
    onDelete: (id) => chatStore.deleteHistory(id),
  })

// Refs
const chatContainer = ref<InstanceType<typeof ElScrollbar> | null>(null)
const inputTextarea = ref<HTMLTextAreaElement | null>(null)
const fileInput = ref<HTMLInputElement | null>(null)
const appendixHistoryPanelRef = ref<InstanceType<typeof AppendixHistoryPanel> | null>(null)
const currentInput = ref('')
const isInputMultiline = ref(false)
interface SelectedSkill {
  name: string
  description?: string
  category?: string
}
const selectedSkills = ref<SelectedSkill[]>([])
const skillSuggestions = ref<SelectedSkill[]>([])
const skillSuggestVisible = ref(false)
const skillSuggestLoading = ref(false)
const skillMentionQuery = ref('')
const modelPopoverVisible = ref(false)
const modelListLoading = ref(false)
const modelList = ref<ModelConfig[]>([])
const selectedModelName = ref('')
const SELECTED_MODEL_STORAGE_KEY = 'chat:selected_model_name'
let skillSearchTimer: number | null = null
let skillSearchRequestId = 0
const sidebarNavRef = ref<InstanceType<typeof GroupedSidebarNav> | null>(null)
const messagesAreaRef = ref<HTMLDivElement | null>(null)
const activeMessageId = ref<string | null>(null)
const attachmentDialogVisible = ref(false)

// 发送按钮图标延迟切换
const showStopIcon = ref(false)
let stopIconTimer: number | null = null
watch(
  () => chatStore.isStreaming,
  (val) => {
    if (val) {
      if (stopIconTimer !== null) {
        clearTimeout(stopIconTimer)
        stopIconTimer = null
      }
      showStopIcon.value = true
    } else {
      stopIconTimer = window.setTimeout(() => {
        showStopIcon.value = false
        stopIconTimer = null
      }, 180)
    }
  },
)

const refreshAppendixHistory = async () => {
  try {
    await appendixHistoryPanelRef.value?.loadAppendixList(1)
  } catch (error) {}
}

let scrollMessageRAF: number | null = null

const navItems = computed(() => sidebarNavRef.value?.navItems || [])

// 响应式检测
const isMobile = ref(window.innerWidth <= 768)
const handleResize = () => {
  isMobile.value = window.innerWidth <= 768
  nextTick(() => requestAnimationFrame(updateChatScrollState))
}
let touchScrollStartY = 0
const markManualScrollIntent = () => {
  pauseAutoScroll()
}
const handleChatWheel = (event: WheelEvent) => {
  if (event.deltaY < 0) {
    markManualScrollIntent()
  }
}
const handleChatTouchStart = (event: TouchEvent) => {
  touchScrollStartY = event.touches[0]?.clientY ?? 0
}
const handleChatTouchMove = (event: TouchEvent) => {
  const currentY = event.touches[0]?.clientY ?? touchScrollStartY
  if (currentY > touchScrollStartY) {
    markManualScrollIntent()
  }
}
const handleChatScrollbarScroll = () => {
  updateChatScrollState()
  updateActiveMessageFromScroll()
}
onMounted(() => {
  window.addEventListener('resize', handleResize)
})
onUnmounted(() => {
  window.removeEventListener('resize', handleResize)
})

const formatUserMessageTime = (timestamp: number) => {
  const date = new Date(timestamp)
  if (Number.isNaN(date.getTime())) {
    return ''
  }
  const hours = String(date.getHours()).padStart(2, '0')
  const minutes = String(date.getMinutes()).padStart(2, '0')
  return `${hours}:${minutes}`
}

const hasInput = computed(() => currentInput.value.trim().length > 0)
const selectedModelLabel = computed(
  () => selectedModelName.value || modelList.value[0]?.name || '暂无模型',
)

const readStoredModelName = () => localStorage.getItem(SELECTED_MODEL_STORAGE_KEY) || ''

const writeStoredModelName = (modelName: string) => {
  if (modelName) {
    localStorage.setItem(SELECTED_MODEL_STORAGE_KEY, modelName)
  } else {
    localStorage.removeItem(SELECTED_MODEL_STORAGE_KEY)
  }
}

const resolveSelectedModelName = () => {
  const storedModelName = readStoredModelName()
  if (
    storedModelName &&
    (modelList.value.length === 0 ||
      modelList.value.some((model) => model.name === storedModelName))
  ) {
    if (selectedModelName.value !== storedModelName) {
      selectedModelName.value = storedModelName
    }
    return storedModelName
  }
  if (selectedModelName.value) {
    return selectedModelName.value
  }
  const firstModelName = modelList.value[0]?.name || ''
  if (firstModelName) {
    selectedModelName.value = firstModelName
    writeStoredModelName(firstModelName)
  }
  return firstModelName
}

const normalizeSkillItem = (skill: SkillApiItem): SelectedSkill | null => {
  const name = skill.name?.trim()
  if (!name) return null
  return {
    name,
    description: skill.description?.trim() || '',
    category: skill.category || '',
  }
}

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

const applySelectedSkill = (skill: SelectedSkill) => {
  const exists = selectedSkills.value.some((item) => item.name === skill.name)
  if (!exists) {
    selectedSkills.value.push(skill)
  }
  removeActiveSkillMention()
  skillSuggestVisible.value = false
  skillMentionQuery.value = ''
  nextTick(() => {
    inputTextarea.value?.focus()
  })
}

const removeSelectedSkill = (skillName: string) => {
  selectedSkills.value = selectedSkills.value.filter((skill) => skill.name !== skillName)
}

const loadSkillSuggestions = async (query: string) => {
  const requestId = ++skillSearchRequestId
  skillSuggestLoading.value = true
  try {
    const response = await searchCachedSkills(query, 5)
    if (requestId !== skillSearchRequestId) return
    const nextSuggestions = response
      .map(normalizeSkillItem)
      .filter((skill): skill is SelectedSkill => !!skill)
      .slice(0, 5)
    skillSuggestions.value = nextSuggestions
    skillSuggestVisible.value = !!getActiveSkillMention(currentInput.value)
    if (query) {
      const exactMatch = nextSuggestions.find((skill) => skill.name === query)
      if (exactMatch) {
        applySelectedSkill(exactMatch)
      }
    }
  } catch (error) {
    if (requestId === skillSearchRequestId) {
      skillSuggestions.value = []
    }
  } finally {
    if (requestId === skillSearchRequestId) {
      skillSuggestLoading.value = false
    }
  }
}

const loadAnswerModels = async () => {
  modelListLoading.value = true
  try {
    modelList.value = await getModelList(isAdminAccount())
    const storedModelName = readStoredModelName()
    if (storedModelName && modelList.value.some((model) => model.name === storedModelName)) {
      selectedModelName.value = storedModelName
    } else if (modelList.value.length > 0) {
      selectedModelName.value = modelList.value[0].name
      writeStoredModelName(selectedModelName.value)
    } else {
      selectedModelName.value = ''
      writeStoredModelName('')
    }
  } catch (error) {
    modelList.value = []
  } finally {
    modelListLoading.value = false
  }
}

const selectAnswerModel = (modelName: string) => {
  selectedModelName.value = modelName
  writeStoredModelName(modelName)
  modelPopoverVisible.value = false
  nextTick(() => {
    inputTextarea.value?.focus()
  })
}

const scheduleSkillSuggestionSearch = (query: string) => {
  if (skillSearchTimer !== null) {
    window.clearTimeout(skillSearchTimer)
  }
  skillSearchTimer = window.setTimeout(
    () => {
      loadSkillSuggestions(query)
    },
    query ? 220 : 0,
  )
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

const buildSkillApiContent = (content: string, skills: SelectedSkill[]) => {
  if (skills.length === 0) return content
  return `${skills.map((skill) => `@${skill.name}`).join(' ')} ${content}`
}

const userMessages = computed(() => {
  return chatStore.messages.filter((msg) => msg.role === 'user')
})

const isChatScrollable = ref(false)
const chatScrollBottomDistance = ref(0)
const SCROLL_TO_BOTTOM_BUTTON_THRESHOLD = 4
const showScrollToBottomButton = computed(
  () =>
    isChatScrollable.value && chatScrollBottomDistance.value > SCROLL_TO_BOTTOM_BUTTON_THRESHOLD,
)

const updateChatScrollState = () => {
  const wrapRef = chatContainer.value?.wrapRef
  if (!wrapRef) {
    isChatScrollable.value = false
    chatScrollBottomDistance.value = 0
    return
  }
  const bottomDistance = Math.max(
    0,
    wrapRef.scrollHeight - wrapRef.scrollTop - wrapRef.clientHeight,
  )
  const atBottom = bottomDistance <= SCROLL_TO_BOTTOM_BUTTON_THRESHOLD
  chatScrollBottomDistance.value = bottomDistance
  isChatScrollable.value = wrapRef.scrollHeight > wrapRef.clientHeight + 1
  isAtBottom.value = atBottom
  isUserScrolling.value = !atBottom
}

const handleScrollToBottomClick = async () => {
  const wrapRef = chatContainer.value?.wrapRef
  if (!wrapRef) return
  wrapRef.scrollTo({
    top: wrapRef.scrollHeight,
    behavior: 'auto',
  })
  isUserScrolling.value = false
  isAtBottom.value = true
  chatScrollBottomDistance.value = 0
  await nextTick()
  requestAnimationFrame(updateChatScrollState)
}

const isLastAssistantMessage = (msg: Message): boolean => {
  if (msg.role !== 'assistant') return false
  const messages = chatStore.messages
  if (messages.length === 0) return false
  const lastAssistantIndex = messages.findLastIndex((m) => m.role === 'assistant')
  return lastAssistantIndex !== -1 && messages[lastAssistantIndex].id === msg.id
}

const scrollToMessage = (id: string) => {
  const element = document.getElementById(`msg-${id}`)
  if (element) {
    activeMessageId.value = id
    requestAnimationFrame(() => {
      element.scrollIntoView({ behavior: 'auto', block: 'start' })
      setTimeout(() => {
        const currentElement = document.getElementById(`msg-${id}`)
        if (currentElement) {
          const container = chatContainer.value?.wrapRef
          if (container) {
            const elementTop = currentElement.offsetTop
            const scrollTop = container.scrollTop
            if (Math.abs(elementTop - scrollTop) > 50) {
              currentElement.scrollIntoView({ behavior: 'smooth', block: 'start' })
            }
          }
        }
      }, 100)
    })
  }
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

const getMessageIdFromElement = (element: Element): string | null => {
  return element.id.startsWith('msg-') ? element.id.slice(4) : null
}

const updateActiveMessageFromScroll = () => {
  const wrapRef = chatContainer.value?.wrapRef
  const messagesArea = messagesAreaRef.value
  if (!wrapRef || !messagesArea) return
  const userMsgElements = Array.from(
    messagesArea.querySelectorAll<HTMLElement>('.message-wrapper.user-message'),
  )
  if (userMsgElements.length === 0) {
    activeMessageId.value = null
    return
  }
  const containerRect = wrapRef.getBoundingClientRect()
  const activationLine = containerRect.top + Math.min(wrapRef.clientHeight * 0.35, 180)
  let activeElement = userMsgElements[0]
  for (const element of userMsgElements) {
    if (element.getBoundingClientRect().top <= activationLine) {
      activeElement = element
    } else {
      break
    }
  }
  const id = getMessageIdFromElement(activeElement)
  if (id && activeMessageId.value !== id) {
    activeMessageId.value = id
  }
}

watch(currentInput, (newVal) => {
  syncSkillMentionState(newVal)
  nextTick(() => {
    const el =
      (inputTextarea.value as any)?.textarea ||
      (inputTextarea.value as any)?.$el?.querySelector('textarea')
    if (el) {
      // 用 rAF 确保浏览器完成布局重算，避免 scrollHeight 是旧值
      requestAnimationFrame(() => {
        const lineHeight = parseFloat(getComputedStyle(el).lineHeight) || 21
        const paddingTop = parseFloat(getComputedStyle(el).paddingTop) || 10
        const paddingBottom = parseFloat(getComputedStyle(el).paddingBottom) || 10
        const singleLineHeight = lineHeight + paddingTop + paddingBottom
        isInputMultiline.value = el.scrollHeight > singleLineHeight + 2
      })
    }
  })
})

const sendCurrentMessage = async () => {
  const message = currentInput.value.trim()
  const skillsForMessage = selectedSkills.value.map((skill) => ({ ...skill }))
  const apiMessage = buildSkillApiContent(message, skillsForMessage)

  if (message) {
    const uploadingFiles = chatStore.uploadedFiles.filter((f) => f.status === 'uploading')
    if (uploadingFiles.length > 0) {
      ElMessage.warning('请等待文件上传完成后再发送消息')
      return
    }
    const hasSuccessfulAttachments = chatStore.uploadedFiles.some(
      (f) => f.status === 'success' && f.file_id,
    )

    currentInput.value = ''
    selectedSkills.value = []
    skillSuggestVisible.value = false
    await nextTick()

    scrollToBottom(chatContainer.value?.wrapRef)

    await chatStore.sendMessage(message, undefined, {
      apiContent: apiMessage,
      skills: skillsForMessage,
      modelName: resolveSelectedModelName() || null,
    })
    await nextTick()
    scrollToBottom(chatContainer.value?.wrapRef)

    if (hasSuccessfulAttachments) {
      await refreshAppendixHistory()
    }
  }
}

const handleQuickStart = async (question: string) => {
  await chatStore.sendMessage(question, undefined, {
    modelName: resolveSelectedModelName() || null,
  })
  await nextTick()
  scrollToBottom(chatContainer.value?.wrapRef)
}

const copyMessage = async (msg: any) => {
  try {
    if (!navigator.clipboard) {
      throw new Error('当前浏览器不支持剪贴板 API')
    }
    const textToCopy = String(msg?.content || '')
    await navigator.clipboard.writeText(textToCopy)
    ElMessage.success('已复制到剪贴板')
  } catch (err) {
    try {
      const textArea = document.createElement('textarea')
      textArea.value = String(msg?.content || '')
      textArea.style.position = 'fixed'
      textArea.style.left = '-9999px'
      document.body.appendChild(textArea)
      textArea.select()
      document.execCommand('copy')
      document.body.removeChild(textArea)
      ElMessage.success('已复制到剪贴板')
    } catch (fallbackErr) {
      ElMessage.error('复制失败，请手动复制')
    }
  }
}

const regenerateResponse = async (msg: any) => {
  if (msg.role !== 'assistant') return
  const messageIndex = chatStore.messages.findIndex((m) => m.id === msg.id)
  if (messageIndex === -1) return
  let userMessage = null
  for (let i = messageIndex - 1; i >= 0; i--) {
    if (chatStore.messages[i].role === 'user') {
      userMessage = chatStore.messages[i]
      break
    }
  }
  if (userMessage) {
    currentInput.value = userMessage.content
    selectedSkills.value = userMessage.skills?.length
      ? userMessage.skills.map((skill) => ({ ...skill }))
      : userMessage.skill
        ? [{ ...userMessage.skill }]
        : []
    if (userMessage.files && userMessage.files.length > 0) {
    }
    await sendCurrentMessage()
  }
}

// 文件上传
const handleFileUpload = () => {
  fileInput.value?.click()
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

const isImageAttachment = (file: { filename: string; file?: File }) => {
  if (file.file?.type.startsWith('image/')) {
    return true
  }
  return /\.(png|jpe?g|gif|webp|bmp|svg)$/i.test(file.filename)
}

const getUploadingStatusText = (file: { filename: string; file?: File }) =>
  isImageAttachment(file) ? '解析中...' : '上传中...'

const normalizePastedFile = (file: File, index: number) => {
  if (file.name && file.name.trim()) {
    return file
  }
  const extension = getExtensionFromMime(file.type) || '.png'
  return new File([file], `pasted-file-${Date.now()}-${index + 1}${extension}`, {
    type: file.type,
    lastModified: file.lastModified,
  })
}

const uploadFiles = async (files: File[]) => {
  if (files.length === 0) return
  const uploadPromises = files.map((file) => chatStore.uploadFile(file))
  await Promise.all(uploadPromises)
}

const handleInputPaste = async (event: ClipboardEvent) => {
  const clipboardItems = Array.from(event.clipboardData?.items || [])
  const pastedFiles = clipboardItems
    .filter((item) => item.kind === 'file')
    .map((item) => item.getAsFile())
    .filter((file): file is File => Boolean(file))
    .map(normalizePastedFile)
  if (pastedFiles.length === 0) {
    return
  }
  event.preventDefault()
  await uploadFiles(pastedFiles)
}

const removeFile = async (filename: string) => {
  await chatStore.removeFile(filename)
}

const retryUploadFile = async (filename: string) => {
  await chatStore.retryUploadFile(filename)
}

const handleOpenAttachmentCenter = () => {
  attachmentDialogVisible.value = true
}

const handleQuoteAppendix = (item: { file_id: string; file_name: string; file_url: string }) => {
  chatStore.addReferencedFile({
    file_id: item.file_id,
    file_name: item.file_name,
    file_url: item.file_url,
  })
}

const handleNavClick = (item: NavItem) => {
  if (item.children?.length) {
    sidebarStore.toggleMenu(item.id)
    sidebarStore.setActiveSubMenu(null)
  } else if (item.link) {
    sidebarStore.setActiveSubMenu(null)
    sidebarStore.setActiveNav(item.id)
  } else {
    sidebarStore.setActiveNav(item.id)
    sidebarStore.setActiveSubMenu(null)
  }
}

const handleSubmenuClick = (child: NavChildItem) => {
  if (!child.link) {
    ElMessage.info('该功能正在开发中')
    return
  }
  const parentItem = navItems.value.find((item) => item.children?.some((c) => c.id === child.id))
  sidebarStore.setActiveSubMenu(child.id)
  if (parentItem) {
    sidebarStore.setActiveNav(parentItem.id)
  } else {
    sidebarStore.setActiveNav(child.id)
  }
}

const handleHistoryClick = (history: HistoryItem, event?: MouseEvent | TouchEvent) => {
  if (isLongPressing.value || longPressId.value === history.id) {
    longPressId.value = null
    return
  }
  try {
    chatStore
      .loadHistory(history)
      .then(async () => {
        await nextTick()
        if (messageObserver) {
          messageObserver.disconnect()
        }
        const userMessages = chatStore.messages.filter((msg) => msg.role === 'user')
        if (userMessages.length > 0) {
          const lastUserMessage = userMessages[userMessages.length - 1]
          activeMessageId.value = lastUserMessage.id
        } else {
          activeMessageId.value = null
        }
        scrollToBottom(chatContainer.value?.wrapRef)
        await nextTick()
        setTimeout(() => {
          observeMessages()
        }, 300)
      })
      .catch((err: any) => {
        ElMessage.error('切换对话失败')
      })
  } catch (err) {
    ElMessage.error('切换对话失败')
  }
}

const handleNewChat = async () => {
  const created = await chatStore.createNewChat()
  if (!created) return
  currentInput.value = ''
  activeMessageId.value = null
  await nextTick()
  scrollToBottom(chatContainer.value?.wrapRef)
}

onMounted(async () => {
  inputTextarea.value?.focus()
  preloadSkillsCache().catch((error) => {})
  loadAnswerModels()
  await chatStore.refreshHistoryList()
  chatStore.generateUser()

  await getQbcCountList()

  isUserScrolling.value = false
  isAtBottom.value = true

  const wrapRef = chatContainer.value?.wrapRef
  if (wrapRef) {
    const scrollHandler = () => {
      handleScroll(wrapRef)
      updateChatScrollState()
      updateActiveMessageFromScroll()
    }
    wrapRef.addEventListener('scroll', scrollHandler)
    ;(wrapRef as any)._scrollHandler = scrollHandler

    await nextTick()
    scrollToBottom(wrapRef)
    requestAnimationFrame(updateChatScrollState)
    requestAnimationFrame(updateActiveMessageFromScroll)
  }

  window.addEventListener('beforeunload', handleBeforeUnload)
  initMessageObserver()
})

let messageObserver: IntersectionObserver | null = null
const initMessageObserver = () => {
  if (!messagesAreaRef.value) return
  const options = {
    root: chatContainer.value?.wrapRef || null,
    rootMargin: '-20% 0px -60% 0px',
    threshold: 0,
  }
  messageObserver = new IntersectionObserver((entries) => {
    const visibleEntries = entries.filter((entry) => entry.isIntersecting)
    if (visibleEntries.length > 0) {
      const topMostEntry = visibleEntries.reduce((prev, current) => {
        return prev.boundingClientRect.top < current.boundingClientRect.top ? prev : current
      })
      const id = topMostEntry.target.id.replace('msg-', '')
      activeMessageId.value = id
    }
  }, options)
  observeMessages()
}

const observeMessages = () => {
  if (!messageObserver) return
  messageObserver.disconnect()
  const userMsgElements =
    messagesAreaRef.value?.querySelectorAll('.message-wrapper.user-message') || []
  userMsgElements.forEach((el) => {
    messageObserver?.observe(el)
  })
}

watch(
  () => chatStore.messages.length,
  (newLength, oldLength) => {
    nextTick(() => {
      observeMessages()
      const lastUserMessage = userMessages.value[userMessages.value.length - 1]
      if (newLength > oldLength && lastUserMessage) {
        activeMessageId.value = lastUserMessage.id
      } else {
        updateActiveMessageFromScroll()
      }
    })
  },
)

watch(
  () => chatStore.messages,
  (newMessages) => {
    if (newMessages.length > 0) {
      if (scrollMessageRAF) {
        cancelAnimationFrame(scrollMessageRAF)
      }
      scrollMessageRAF = requestAnimationFrame(() => {
        smartScrollToBottom(chatContainer.value?.wrapRef, chatStore.isStreaming)
        requestAnimationFrame(updateChatScrollState)
        requestAnimationFrame(updateActiveMessageFromScroll)
      })
    }
  },
  { deep: true },
)

watch(
  () => chatStore.currentHistoryId,
  (newId, oldId) => {
    if (oldId) {
      chatStore.tempInputs.set(oldId, currentInput.value)
    }
    if (newId) {
      const saved = chatStore.tempInputs.get(newId)
      currentInput.value = saved || ''
    }
  },
)

const handleBeforeUnload = async (e: BeforeUnloadEvent) => {
  if (chatStore.messages.length > 0 && chatStore.currentHistoryId) {
    try {
      await chatStore.autoSaveConversation()
    } catch (err) {}
  }
}

onUnmounted(() => {
  if (skillSearchTimer !== null) {
    window.clearTimeout(skillSearchTimer)
    skillSearchTimer = null
  }
  if (stopIconTimer !== null) {
    clearTimeout(stopIconTimer)
    stopIconTimer = null
  }
  const wrapRef = chatContainer.value?.wrapRef
  if (wrapRef) {
    const scrollHandler = (wrapRef as any)._scrollHandler
    if (scrollHandler) {
      wrapRef.removeEventListener('scroll', scrollHandler)
      delete (wrapRef as any)._scrollHandler
    }
  }
  if (messageObserver) {
    messageObserver.disconnect()
    messageObserver = null
  }
  window.removeEventListener('beforeunload', handleBeforeUnload)
  if (chatStore.messages.length > 0 && chatStore.currentHistoryId) {
    chatStore.autoSaveConversation().catch((err: any) => {})
  }
})
</script>

<template>
  <div class="ai-assistant-app">
    <!-- 侧边导航栏 -->
    <GroupedSidebarNav
      ref="sidebarNavRef"
      @nav-click="handleNavClick"
      @submenu-click="handleSubmenuClick"
      @new-chat="handleNewChat"
      @history-click="handleHistoryClick"
      @attachment-center="handleOpenAttachmentCenter"
    />

    <!-- 主内容区 -->
    <main class="main-content">
      <!-- 用户按钮 -->
      <div class="main-content__user">
        <el-popover
          v-model:visible="userMenuVisible"
          placement="bottom-end"
          trigger="click"
          :width="240"
          :show-arrow="false"
          popper-class="chat-user-popover"
        >
          <div class="chat-user-popover__inner">
            <!-- 用户信息 -->
            <div class="chat-user-popover__profile">
              <div class="chat-user-popover__avatar">
                <el-icon><User /></el-icon>
              </div>
              <div class="chat-user-popover__info">
                <div class="chat-user-popover__name">{{ userDisplayName }}</div>
                <div class="chat-user-popover__dept">{{ userDepartment }}</div>
              </div>
            </div>
            <!-- 分隔线 -->
            <div class="chat-user-popover__divider"></div>
            <!-- 菜单选项 -->
            <div class="chat-user-popover__menu">
              <button
                v-if="showAdminManagement"
                class="chat-user-popover__menu-item"
                type="button"
                @click="handleAdminManagement"
              >
                <el-icon><Monitor /></el-icon>
                <span>后台管理</span>
              </button>
              <button
                class="chat-user-popover__menu-item"
                type="button"
                @click="handleSystemSettings"
              >
                <el-icon><Setting /></el-icon>
                <span>系统设置</span>
              </button>
              <button
                class="chat-user-popover__menu-item chat-user-popover__menu-item--danger"
                type="button"
                @click="handleLogout"
              >
                <el-icon><SwitchButton /></el-icon>
                <span>退出登录</span>
              </button>
            </div>
          </div>
          <template #reference>
            <button class="main-content__user-btn" type="button" aria-label="用户设置">
              <el-icon :size="20"><User /></el-icon>
            </button>
          </template>
        </el-popover>
      </div>

      <!-- 附件中心弹窗 -->
      <AppendixHistoryPanel
        ref="appendixHistoryPanelRef"
        v-model:visible="attachmentDialogVisible"
        mode="dialog"
        @quote="handleQuoteAppendix"
      />

      <!-- 聊天区域 -->
      <el-scrollbar
        ref="chatContainer"
        class="chat-container"
        :class="{ 'chat-container--hidden': !chatStore.hasMessages }"
        always
        @wheel.passive="handleChatWheel"
        @touchstart.passive="handleChatTouchStart"
        @touchmove.passive="handleChatTouchMove"
        @scroll="handleChatScrollbarScroll"
      >
        <div v-if="chatStore.hasMessages" class="messages-container-wrapper">
          <ConversationToc
            v-show="userMessages.length >= 2"
            :messages="userMessages"
            :active-id="activeMessageId"
            @scroll-to="scrollToMessage"
          />

          <div class="messages-area" ref="messagesAreaRef">
            <div
              v-for="msg in chatStore.messages"
              :key="msg.id"
              class="message-wrapper"
              :id="`msg-${msg.id}`"
              :class="{ 'user-message': msg.role === 'user' }"
            >
              <div class="message" :class="msg.role">
                <div class="message-avatar">
                  <img
                    v-if="msg.role === 'assistant'"
                    src="@/assets/icons/chat/icon-chat-assistant.png"
                    alt="用户"
                    class="avatar-img"
                  />
                  <img
                    v-else
                    src="@/assets/icons/chat/icon-chat-assistant7.png"
                    alt="AI助手"
                    class="avatar-img"
                  />
                </div>
                <div class="message-content">
                  <div v-if="msg.role === 'user'" class="message-text user-text">
                    <SmartMessageRenderer
                      :message="msg"
                      @expand-change="handleExpandChange"
                      @send-message="handleQuickStart"
                    />
                  </div>

                  <div v-else class="message-text">
                    <SmartMessageRenderer
                      :message="msg"
                      @expand-change="handleExpandChange"
                      @send-message="handleQuickStart"
                    />
                    <div
                      v-if="
                        (chatStore.isStreaming || chatStore.isTyping) && isLastAssistantMessage(msg)
                      "
                      class="thinking-container"
                    >
                      <span class="thinking-label">正在思考</span>
                      <div class="thinking-dots"><span></span><span></span><span></span></div>
                    </div>
                  </div>
                </div>
              </div>

              <div
                class="message-actions-container"
                :class="{ 'message-actions-user': msg.role === 'user' }"
                v-if="msg.content && (!chatStore.isStreaming || !isLastAssistantMessage(msg))"
              >
                <div class="message-actions">
                  <el-tooltip
                    :content="msg.role === 'user' ? '复制消息' : '复制回答'"
                    placement="top"
                  >
                    <el-button
                      size="small"
                      type="text"
                      @click="copyMessage(msg)"
                      class="action-btn"
                    >
                      <el-icon size="16"><CopyDocument /></el-icon>
                    </el-button>
                  </el-tooltip>

                  <span v-if="msg.role === 'user'" class="message-time message-time--user">
                    {{ formatUserMessageTime(msg.timestamp) }}
                  </span>

                  <el-tooltip
                    content="重新生成回答"
                    placement="top"
                    v-if="msg.role === 'assistant'"
                  >
                    <el-button
                      size="small"
                      type="text"
                      @click="regenerateResponse(msg)"
                      class="action-btn"
                    >
                      <el-icon size="16"><Refresh /></el-icon>
                    </el-button>
                  </el-tooltip>
                </div>
              </div>
            </div>
          </div>
        </div>
      </el-scrollbar>

      <div v-if="showScrollToBottomButton" class="scroll-to-bottom-action">
        <button
          type="button"
          class="scroll-to-bottom-button"
          aria-label="滚动到底部"
          title="滚动到底部"
          @click="handleScrollToBottomClick"
        >
          <span v-if="chatStore.isStreaming" class="scroll-to-bottom-loading" aria-hidden="true">
            <span></span>
            <span></span>
            <span></span>
          </span>
          <img v-else :src="arrowBottomIcon" alt="" class="scroll-to-bottom-icon" />
        </button>
      </div>

      <!-- 底部区域：欢迎语 + 输入框 -->
      <div class="bottom-section" :class="{ 'bottom-section--welcome': !chatStore.hasMessages }">
        <div v-if="!chatStore.hasMessages" class="welcome-screen">
          <h1>今天，有什么新想法？</h1>
        </div>

        <!-- 输入区域 -->
        <div class="input-area">
          <div
            class="input-wrapper style-comet"
            :class="{ 'neon-active': chatStore.isStreaming || chatStore.isTyping }"
          >
            <div v-if="selectedSkills.length" class="skill-mention-chips">
              <div v-for="skill in selectedSkills" :key="skill.name" class="skill-mention-chip">
                <span class="skill-mention-chip__mark">@</span>
                <span class="skill-mention-chip__name">{{ skill.name }}</span>
                <span v-if="skill.category" class="skill-mention-chip__category">
                  {{ skill.category }}
                </span>
                <button
                  type="button"
                  class="skill-mention-chip__remove"
                  @click="removeSelectedSkill(skill.name)"
                >
                  <el-icon size="12"><Close /></el-icon>
                </button>
              </div>
            </div>

            <div v-if="skillSuggestVisible" class="skill-mention-panel">
              <div class="skill-mention-panel__header">
                <span>
                  {{ skillMentionQuery ? `匹配"${skillMentionQuery}"` : '选择技能' }}
                </span>
                <span v-if="skillSuggestLoading">查询中...</span>
              </div>
              <button
                v-for="skill in skillSuggestions"
                :key="skill.name"
                class="skill-mention-option"
                type="button"
                @mousedown.prevent="applySelectedSkill(skill)"
              >
                <span class="skill-mention-option__name">@{{ skill.name }}</span>
                <span class="skill-mention-option__desc">
                  {{ skill.description || skill.category || '暂无描述' }}
                </span>
              </button>
              <div
                v-if="!skillSuggestLoading && skillSuggestions.length === 0"
                class="skill-mention-panel__empty"
              >
                未找到匹配技能
              </div>
            </div>

            <!-- 文件展示区域 -->
            <div v-if="chatStore.uploadedFiles.length > 0" class="file-display">
              <div v-for="file in chatStore.uploadedFiles" :key="file.filename" class="file-item">
                <img :src="getFileIcon(file.filename)" :alt="file.filename" class="file-icon" />
                <div class="file-info">
                  <span class="file-name">{{ file.filename }}</span>
                  <div class="file-status">
                    <span v-if="file.status === 'uploading'" class="status-uploading">
                      {{ getUploadingStatusText(file) }}
                    </span>
                    <span v-else-if="file.status === 'success'" class="status-success">
                      上传成功
                    </span>
                    <span
                      v-else-if="file.status === 'error'"
                      class="status-error"
                      @click="retryUploadFile(file.filename)"
                    >
                      重新上传
                    </span>
                  </div>
                </div>
                <button class="file-remove-btn" @click="removeFile(file.filename)">
                  <el-icon size="10"><Close /></el-icon>
                </button>
              </div>
            </div>

            <div class="input-row" :class="{ 'input-row--multiline': isInputMultiline }">
              <!-- 上传按钮 - 最左侧 -->
              <el-tooltip
                content="支持 图片、PDF、Word、Excel、CSV、TXT、MD 格式文件"
                placement="top"
                :show-after="300"
              >
                <el-button class="upload-btn" type="text" @click="handleFileUpload">
                  <img
                    src="@/assets/icons/chat/icon-chat-uploadfile.png"
                    alt="上传文件"
                    style="width: 20px; height: 20px"
                  />
                </el-button>
              </el-tooltip>

              <!-- 文本输入 -->
              <el-input
                ref="inputTextarea"
                v-model="currentInput"
                type="textarea"
                :rows="1"
                :autosize="{ minRows: 1, maxRows: 4 }"
                placeholder="输入你的问题..."
                @keydown.enter.exact.prevent="sendCurrentMessage"
                @paste="handleInputPaste"
                class="message-input"
              />

              <!-- 模型切换按钮 -->
              <el-popover
                v-model:visible="modelPopoverVisible"
                placement="top-start"
                trigger="click"
                :width="240"
                :show-arrow="false"
                popper-class="model-select-popover"
              >
                <div class="model-select-panel">
                  <div class="model-select-panel__header">
                    <span>选择模型</span>
                  </div>
                  <div v-if="modelListLoading" class="model-select-empty">加载中...</div>
                  <template v-else>
                    <button
                      v-for="model in modelList"
                      :key="model.name"
                      class="model-select-option"
                      :class="{ 'model-select-option--active': selectedModelName === model.name }"
                      type="button"
                      @click="selectAnswerModel(model.name)"
                    >
                      <span class="model-select-option__main">
                        <span class="model-select-option__name">{{ model.name }}</span>
                      </span>
                      <el-icon v-if="selectedModelName === model.name"><Check /></el-icon>
                    </button>
                    <div v-if="modelList.length === 0" class="model-select-empty">暂无可用模型</div>
                  </template>
                </div>
                <template #reference>
                  <button class="input-model-trigger" type="button" :title="selectedModelLabel">
                    <span>{{ selectedModelLabel }}</span>
                    <el-icon
                      :size="12"
                      class="model-trigger-arrow"
                      :class="{ 'model-trigger-arrow--open': modelPopoverVisible }"
                      ><ArrowDown
                    /></el-icon>
                  </button>
                </template>
              </el-popover>

              <!-- 发送按钮 -->
              <Transition name="send-btn-pop">
                <el-button
                  v-show="hasInput || chatStore.isStreaming"
                  class="send-btn"
                  :class="{ 'send-btn--active': hasInput }"
                  type="primary"
                  @click="chatStore.isStreaming ? chatStore.stopStreaming() : sendCurrentMessage()"
                >
                  <img
                    v-if="showStopIcon"
                    src="@/assets/icons/chat/icon-chat-stop.png"
                    alt="停止"
                    style="width: 18px; height: 18px"
                  />
                  <img
                    v-else
                    src="@/assets/icons/chat/icon-chat-send.png"
                    alt="发送"
                    style="width: 18px; height: 18px"
                  />
                </el-button>
              </Transition>
            </div>
          </div>
          <!-- 隐藏的文件输入 -->
          <input
            ref="fileInput"
            type="file"
            multiple
            style="display: none"
            accept=".pdf,.docx,.doc,.xlsx,.xls,.csv,.txt,.md,.png,.jpg"
            @change="onFileSelected"
          />
        </div>
        <div class="input-tips">AI也会犯错，请仔细甄别</div>
      </div>

      <div class="footer-support">
        技术支撑：中国电信集团江苏省电信公司、南京浩树科技有限公司，联系人：杨汝乾
        联系方式：13951626907
      </div>
    </main>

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
