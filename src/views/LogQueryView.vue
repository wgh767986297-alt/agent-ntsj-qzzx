<template>
  <div
    class="log-query-page"
    :class="{
      'log-query-page--detail-open': conversationDetailVisible,
      'log-query-page--embedded': props.embedded,
    }"
  >
    <header class="apple-page-header">
      <div class="apple-header-left">
        <div class="apple-title-group">
          <button v-if="!props.embedded" class="apple-back-btn" type="button" @click="goBack">
            <svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
              <polyline points="15 18 9 12 15 6" />
            </svg>
            <span>返回</span>
          </button>
          <h1>日志查询</h1>
        </div>

        <div ref="toggleTrackRef" class="apple-segmented" role="tablist" aria-label="日志类型">
          <span
            class="apple-segmented__thumb"
            :style="indicatorStyle"
            aria-hidden="true"
          ></span>
          <button
            v-for="option in logTypeOptions"
            :key="option.value"
            :ref="(el) => setTabRef(option.value, el)"
            role="tab"
            class="apple-segmented__item"
            :class="{ 'is-active': activeLogType === option.value }"
            :aria-selected="activeLogType === option.value"
            type="button"
            @click="handleLogTypeChange(option.value)"
          >
            <span>{{ option.label }}</span>
          </button>
        </div>
      </div>

      <div class="apple-header-filters">
        <el-input
          v-model="searchKeyword"
          class="apple-search-input"
          clearable
          :placeholder="searchPlaceholder"
          @keyup.enter="handleQuerySubmit"
          @clear="handleQuerySubmit"
        />

        <el-date-picker
          v-model="dateRange"
          class="apple-date-range"
          type="daterange"
          start-placeholder="开始日期"
          end-placeholder="结束日期"
          range-separator="至"
          value-format="YYYYMMDD"
        />

        <div class="log-query-actions">
          <button
            type="button"
            class="apple-primary-btn"
            :disabled="loading"
            @click="handleQuerySubmit"
          >
            {{ loading ? '搜索中' : '搜索' }}
          </button>
          <button
            type="button"
            class="apple-glass-btn"
            :disabled="loading"
            @click="handleQueryReset"
          >
            重置
          </button>
        </div>

        <UsageThemeToggle v-if="!props.embedded" />
      </div>
    </header>

    <div
      class="log-workspace"
      :class="{ 'log-workspace--split': activeLogType === 'conversation' && conversationDetailVisible }"
    >
      <main class="apple-panel">
        <div class="apple-panel-body">
          <div v-if="loading" class="apple-list-skeleton" aria-busy="true" aria-label="日志查询中">
            <div v-for="index in 7" :key="`log-loading-row-${index}`" class="apple-list-skeleton__row">
              <span class="apple-list-skeleton__line"></span>
              <span class="apple-list-skeleton__line apple-list-skeleton__line--short"></span>
              <span class="apple-list-skeleton__line"></span>
              <span class="apple-list-skeleton__line apple-list-skeleton__line--short"></span>
            </div>
          </div>

          <div v-else-if="pagedRows.length === 0" class="apple-empty-state">
            暂无匹配日志
          </div>

          <div v-else-if="activeLogType === 'login'" class="apple-list-scroll" role="list">
            <div class="apple-list-head apple-list-head--login" aria-hidden="true">
              <span>用户</span>
              <span>账号</span>
              <span>登录 IP</span>
              <span>登录时间</span>
            </div>

            <div
              v-for="(row, index) in pagedRows as NormalizedLoginLog[]"
              :key="row.id || index"
              class="apple-log-row apple-log-row--login"
              role="listitem"
            >
              <span class="apple-primary-text" :title="row.username || ''">{{ row.username || '-' }}</span>
              <span class="apple-cell-mono" :title="row.account || ''">{{ row.account || '-' }}</span>
              <span class="apple-cell-mono apple-cell-muted" :title="row.loginip || ''">{{ row.loginip || '-' }}</span>
              <span class="apple-cell-mono apple-cell-muted" :title="row.logindateText || ''">{{ row.logindateText || '-' }}</span>
            </div>
          </div>

          <div v-else class="apple-list-scroll" role="list">
            <div class="apple-list-head apple-list-head--conv" aria-hidden="true">
              <span>对话</span>
              <span>账号</span>
              <span>更新时间</span>
              <span class="is-end">消息</span>
            </div>

            <button
              v-for="row in pagedRows as NormalizedConversationLog[]"
              :key="row.id"
              type="button"
              class="apple-log-row apple-log-row--conv"
              :class="{ 'is-selected': isConversationDetailActive(row) }"
              @click="openConversationDetail(row)"
            >
              <div class="apple-conv-title-col">
                <span class="apple-primary-text" :title="row.title">{{ row.title || '未知对话' }}</span>
                <span v-if="!conversationDetailVisible" class="apple-conv-preview">
                  {{ row.contentPreview }}
                </span>
              </div>
              <span class="apple-cell-mono" :title="row.account">{{ row.account || '-' }}</span>
              <span class="apple-cell-mono apple-cell-muted" :title="row.updateTimeText">{{ row.updateTimeText || '-' }}</span>
              <div class="apple-conv-accessory">
                <span>{{ row.messages.length }} 条</span>
                <svg viewBox="0 0 24 24" width="14" height="14" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
                  <polyline points="9 18 15 12 9 6" />
                </svg>
              </div>
            </button>
          </div>
        </div>

        <div class="log-pagination">
          <el-pagination
            v-model:current-page="currentPage"
            v-model:page-size="pageSize"
            :page-sizes="[10, 20, 50]"
            :total="filteredRows.length"
            layout="total, prev, pager, next"
            background
          />
        </div>
      </main>

      <Transition name="inspector-slide">
        <aside
          v-if="activeLogType === 'conversation' && conversationDetailVisible"
          class="conversation-inspector"
          aria-label="对话详情"
        >
          <header class="conversation-detail__header">
            <div class="conversation-detail__title-block">
              <h2>{{ selectedConversation?.title || '对话详情' }}</h2>
              <div class="conversation-detail__meta">
                <span>{{ selectedConversation?.account || '-' }}</span>
                <span v-if="selectedConversation?.updateTimeText">
                  {{ selectedConversation.updateTimeText }}
                </span>
                <span v-if="selectedConversation?.ip">
                  {{ selectedConversation.ip }}
                </span>
              </div>
            </div>
            <button
              type="button"
              class="apple-close-circle"
              aria-label="关闭"
              @click="closeConversationDetail"
            >
              <svg viewBox="0 0 24 24" width="14" height="14" fill="none" stroke="currentColor" stroke-width="2.3" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
                <line x1="18" y1="6" x2="6" y2="18" />
                <line x1="6" y1="6" x2="18" y2="18" />
              </svg>
            </button>
          </header>

          <div class="conversation-detail__body">
            <div v-if="!selectedConversation?.messages.length" class="apple-empty-state">
              暂无对话内容
            </div>
            <template v-else>
              <div
                v-for="(message, index) in selectedConversation.messages"
                :key="`${selectedConversation.id}-${index}`"
                class="apple-bubble-row"
                :class="{
                  'apple-bubble-row--user': message.role === 'user',
                  'apple-bubble-row--assistant': message.role !== 'user',
                }"
              >
                <div class="apple-bubble">
                  <div
                    v-if="message.thinkingBlocks.length || message.toolCallGroups.length"
                    class="apple-insight-group"
                  >
                    <details
                      v-for="(thinking, thinkingIndex) in message.thinkingBlocks"
                      :key="`thinking-${thinkingIndex}`"
                      class="apple-disclosure"
                    >
                      <summary>
                        <span>思考过程</span>
                        <em>展开</em>
                      </summary>
                      <div
                        class="apple-disclosure__body markdown-body"
                        v-html="renderConversationMarkdown(thinking.content)"
                      ></div>
                    </details>

                    <details
                      v-for="(group, toolIndex) in message.toolCallGroups"
                      :key="`tool-${toolIndex}`"
                      class="apple-disclosure"
                    >
                      <summary>
                        <span>{{ getToolDisplayName(group.toolCall.toolName) }}</span>
                        <em>{{ group.toolResult ? '已完成' : '执行中' }}</em>
                      </summary>
                      <div class="apple-disclosure__body">
                        <div v-if="group.toolCall.toolArgs" class="conversation-tool-args">
                          <strong>调用参数</strong>
                          <pre>{{ formatToolArgs(group.toolCall.toolArgs) }}</pre>
                        </div>
                        <div
                          v-if="group.toolCall.content"
                          class="markdown-body"
                          v-html="renderConversationMarkdown(group.toolCall.content)"
                        ></div>
                        <div v-if="group.toolResult" class="conversation-tool-result">
                          <strong>返回结果</strong>
                          <div
                            class="markdown-body"
                            v-html="renderConversationMarkdown(group.toolResult.content)"
                          ></div>
                        </div>
                      </div>
                    </details>
                  </div>

                  <div
                    v-if="getMessageTextContent(message)"
                    class="apple-bubble__content markdown-body"
                    v-html="renderConversationMarkdown(getMessageTextContent(message))"
                  ></div>
                  <div
                    v-else-if="!message.thinkingBlocks.length && !message.toolCallGroups.length"
                    class="apple-bubble__content"
                  >
                    -
                  </div>
                </div>
              </div>
            </template>
          </div>
        </aside>
      </Transition>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed, nextTick, onMounted, onUnmounted, ref, watch, type ComponentPublicInstance } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { ElMessage } from 'element-plus'
import MarkdownIt from 'markdown-it'
import DOMPurify from 'dompurify'
import { normalizeStreamingMarkdown } from '@/utils/markdownStream'
import { normalizeStreamingUrls } from '@/utils/markdownUrl'
import UsageThemeToggle from '@/components/usage/UsageThemeToggle.vue'
import {
  ADMIN_PREVIEW_ENABLED,
  previewConversationLogs,
  previewLoginLogs,
} from '@/utils/adminPreview'
import { isAdminAccount } from '@/utils/auth'
import {
  getConversationLogs,
  getLoginLogs,
  type ConversationLogItem,
  type LoginLogItem,
} from '@/api/logQuery'

const props = withDefaults(defineProps<{ embedded?: boolean; preview?: boolean }>(), {
  embedded: false,
  preview: false,
})
const route = useRoute()
const isPreviewMode = computed(
  () =>
    props.preview ||
    (ADMIN_PREVIEW_ENABLED && route.query.demo === '1' && !isAdminAccount()),
)

type LogType = 'login' | 'conversation'

interface NormalizedLoginLog extends LoginLogItem {
  logindateText: string
}

interface NormalizedConversationLog {
  id: string
  sessionId: string
  account: string
  title: string
  ip: string
  content: string
  contentPreview: string
  messages: ConversationMessage[]
  updateTimeRaw: string
  createTimeRaw: string
  updateTimeText: string
  createTimeText: string
}

interface ConversationMessage {
  role: string
  content: string
  contentBlocks: ConversationContentBlock[]
  thinkingBlocks: ConversationThinkingBlock[]
  toolCallGroups: ConversationToolCallGroup[]
}

interface ConversationContentBlock {
  type: 'text' | 'thinking' | 'tool_call' | 'tool_result'
  content: string
  toolName?: string
  toolArgs?: unknown
}

interface ConversationThinkingBlock {
  content: string
}

interface ConversationToolCallGroup {
  toolCall: ConversationContentBlock
  toolResult?: ConversationContentBlock
}

const router = useRouter()
const activeLogType = ref<LogType>('login')
const searchKeyword = ref('')
const loading = ref(false)
const loginRows = ref<NormalizedLoginLog[]>([])
const conversationRows = ref<NormalizedConversationLog[]>([])
const currentPage = ref(1)
const pageSize = ref(10)
const conversationDetailVisible = ref(false)
const selectedConversation = ref<NormalizedConversationLog | null>(null)

const toggleTrackRef = ref<HTMLElement | null>(null)
const tabButtonRefs = new Map<LogType, HTMLButtonElement>()
const indicatorStyle = ref<{ width: string; transform: string; opacity: number }>({
  width: '0px',
  transform: 'translate3d(0, 0, 0)',
  opacity: 0,
})
let resizeObserver: ResizeObserver | null = null

const setTabRef = (key: LogType, el: Element | ComponentPublicInstance | null) => {
  if (el instanceof HTMLButtonElement) {
    tabButtonRefs.set(key, el)
  } else {
    tabButtonRefs.delete(key)
  }
}

const updateToggleIndicator = () => {
  const activeEl = tabButtonRefs.get(activeLogType.value)
  if (!activeEl) return
  indicatorStyle.value = {
    width: `${activeEl.offsetWidth}px`,
    transform: `translate3d(${activeEl.offsetLeft}px, 0, 0)`,
    opacity: 1,
  }
}

const conversationMarkdown = new MarkdownIt({
  html: false,
  linkify: true,
  typographer: true,
  breaks: true,
})

conversationMarkdown.renderer.rules.link_open = function (tokens, idx, options, env, self) {
  const token = tokens[idx]
  token.attrSet('target', '_blank')
  token.attrSet('rel', 'noopener noreferrer')
  return self.renderToken(tokens, idx, options)
}

const dateRange = ref<[string, string] | null>(null)

const logTypeOptions = [
  { value: 'login' as const, label: '登录日志' },
  { value: 'conversation' as const, label: '对话日志' },
]

const searchPlaceholder = computed(() =>
  activeLogType.value === 'login' ? '账号、姓名或 IP' : '账号或对话标题',
)

const filteredRows = computed(() => {
  if (activeLogType.value === 'login') {
    return filterLoginRows(loginRows.value)
  }

  const keyword = searchKeyword.value.trim().toLowerCase()
  return conversationRows.value.filter((row) => {
    if (!isConversationTimeInRange(row)) {
      return false
    }

    if (!keyword) {
      return true
    }

    return [row.account, row.title, row.contentPreview].some((value) =>
      String(value || '')
        .toLowerCase()
        .includes(keyword),
    )
  })
})

const pagedRows = computed(() => {
  const start = (currentPage.value - 1) * pageSize.value
  return filteredRows.value.slice(start, start + pageSize.value)
})

const goBack = () => {
  void router.push('/')
}

const formatBackendTime = (value?: string) => {
  if (!value) return ''

  const text = String(value)
  if (/^\d{14}$/.test(text)) {
    return `${text.slice(0, 4)}-${text.slice(4, 6)}-${text.slice(6, 8)} ${text.slice(
      8,
      10,
    )}:${text.slice(10, 12)}:${text.slice(12, 14)}`
  }

  if (/^\d{8}$/.test(text)) {
    return `${text.slice(0, 4)}-${text.slice(4, 6)}-${text.slice(6, 8)}`
  }

  return text
}

const isTimeInRange = (value?: string) => {
  if (!dateRange.value || dateRange.value.length !== 2) {
    return true
  }

  const time = String(value || '')
  if (!/^\d{14}$/.test(time)) {
    return false
  }

  const [startTime, endTime] = dateRange.value
  const startDateTime = startTime ? `${startTime}000000` : ''
  const endDateTime = endTime ? `${endTime}235959` : ''
  return (!startDateTime || time >= startDateTime) && (!endDateTime || time <= endDateTime)
}

const filterLoginRows = (rows: NormalizedLoginLog[]) => {
  const keyword = searchKeyword.value.trim().toLowerCase()

  return rows.filter((row) => {
    const matchedKeyword =
      !keyword ||
      [row.account, row.username, row.loginip].some((value) =>
        String(value || '')
          .toLowerCase()
          .includes(keyword),
      )
    return matchedKeyword && isTimeInRange(row.logindate)
  })
}

const isConversationTimeInRange = (row: NormalizedConversationLog) => {
  if (!dateRange.value || dateRange.value.length !== 2) {
    return true
  }

  const time = row.updateTimeRaw || row.createTimeRaw
  if (!/^\d{14}$/.test(time)) {
    return false
  }

  const [startDate, endDate] = dateRange.value
  const startDateTime = startDate ? `${startDate}000000` : ''
  const endDateTime = endDate ? `${endDate}235959` : ''
  return (!startDateTime || time >= startDateTime) && (!endDateTime || time <= endDateTime)
}

const normalizeLoginRows = (items: LoginLogItem[]): NormalizedLoginLog[] => {
  return items.map((item, index) => ({
    ...item,
    id: item.id || `${item.account || 'login'}-${item.logindate || index}`,
    account: item.account || '',
    username: item.username || '',
    loginip: item.loginip || '',
    logindateText: formatBackendTime(item.logindate),
  }))
}

const normalizeMessageRole = (role?: string) => {
  return role === 'user' ? 'user' : 'assistant'
}

const normalizeContentBlock = (block: unknown): ConversationContentBlock | null => {
  if (!block || typeof block !== 'object') {
    return null
  }

  const record = block as Record<string, unknown>
  const type = record.type
  if (type !== 'text' && type !== 'thinking' && type !== 'tool_call' && type !== 'tool_result') {
    return null
  }

  return {
    type,
    content: String(record.content || '').trim(),
    toolName: typeof record.toolName === 'string' ? record.toolName : undefined,
    toolArgs: record.toolArgs,
  }
}

const normalizeThinkingBlocks = (
  message: Record<string, unknown>,
  contentBlocks: ConversationContentBlock[],
): ConversationThinkingBlock[] => {
  const fromThinkingBlocks = Array.isArray(message.thinkingBlocks)
    ? message.thinkingBlocks
        .map((block) => {
          if (!block || typeof block !== 'object') return null
          const content = String((block as Record<string, unknown>).content || '').trim()
          return content ? { content } : null
        })
        .filter((block): block is ConversationThinkingBlock => !!block)
    : []

  const fromContentBlocks = contentBlocks
    .filter((block) => block.type === 'thinking' && block.content)
    .map((block) => ({ content: block.content }))

  return [...fromThinkingBlocks, ...fromContentBlocks]
}

const normalizeToolCallGroups = (
  message: Record<string, unknown>,
  contentBlocks: ConversationContentBlock[],
): ConversationToolCallGroup[] => {
  if (Array.isArray(message.toolCallGroups)) {
    return message.toolCallGroups
      .map((group): ConversationToolCallGroup | null => {
        if (!group || typeof group !== 'object') return null
        const record = group as Record<string, unknown>
        const toolCall = normalizeContentBlock(record.toolCall)
        if (!toolCall) return null
        const toolResult = normalizeContentBlock(record.toolResult)
        const normalizedGroup: ConversationToolCallGroup = { toolCall }
        if (toolResult) {
          normalizedGroup.toolResult = toolResult
        }
        return normalizedGroup
      })
      .filter((group): group is ConversationToolCallGroup => !!group)
  }

  const groups: ConversationToolCallGroup[] = []
  for (const block of contentBlocks) {
    if (block.type === 'tool_call') {
      groups.push({ toolCall: block })
    } else if (block.type === 'tool_result' && groups.length) {
      groups[groups.length - 1].toolResult = block
    }
  }
  return groups
}

const parseConversationMessages = (content?: string): ConversationMessage[] => {
  if (!content) {
    return []
  }

  try {
    const parsed = JSON.parse(content) as Array<{ role?: string; content?: string }>
    if (Array.isArray(parsed)) {
      return parsed
        .map((message) => {
          const record = (message || {}) as Record<string, unknown>
          const contentBlocks = Array.isArray(record.contentBlocks)
            ? record.contentBlocks
                .map(normalizeContentBlock)
                .filter((block): block is ConversationContentBlock => !!block)
            : []
          const textFromBlocks = contentBlocks
            .filter((block) => block.type === 'text')
            .map((block) => block.content)
            .join('\n\n')
            .trim()

          return {
            role: normalizeMessageRole(String(record.role || '')),
            content: textFromBlocks || String(record.content || '').trim(),
            contentBlocks,
            thinkingBlocks: normalizeThinkingBlocks(record, contentBlocks),
            toolCallGroups: normalizeToolCallGroups(record, contentBlocks),
          }
        })
        .filter(
          (message) =>
            message.content || message.thinkingBlocks.length || message.toolCallGroups.length,
        )
    }
  } catch {
    return [
      {
        role: 'assistant',
        content,
        contentBlocks: [],
        thinkingBlocks: [],
        toolCallGroups: [],
      },
    ]
  }

  return []
}

const buildConversationPreview = (messages: ConversationMessage[]) => {
  const firstUserMessage = messages.find((message) => message.role === 'user')?.content
  const firstAssistantMessage = messages.find((message) => message.role !== 'user')?.content
  const preview = firstUserMessage || firstAssistantMessage || ''
  return preview.length > 80 ? `${preview.slice(0, 80)}...` : preview || '-'
}

const renderConversationMarkdown = (content: string) => {
  const rendered = conversationMarkdown.render(
    normalizeStreamingUrls(normalizeStreamingMarkdown(content || '')),
  )

  return DOMPurify.sanitize(rendered, {
    ALLOWED_TAGS: [
      'p',
      'br',
      'strong',
      'em',
      'u',
      's',
      'code',
      'pre',
      'blockquote',
      'h1',
      'h2',
      'h3',
      'h4',
      'h5',
      'h6',
      'ul',
      'ol',
      'li',
      'table',
      'thead',
      'tbody',
      'tr',
      'th',
      'td',
      'a',
      'span',
    ],
    ALLOWED_ATTR: ['href', 'title', 'class', 'target', 'rel'],
    FORBID_TAGS: ['script', 'style', 'iframe', 'object', 'embed', 'form', 'input'],
    FORBID_ATTR: ['onload', 'onclick', 'onmouseover'],
  })
}

const getMessageTextContent = (message: ConversationMessage) => {
  const textFromBlocks = message.contentBlocks
    .filter((block) => block.type === 'text')
    .map((block) => block.content)
    .join('\n\n')
    .trim()

  return textFromBlocks || message.content.trim()
}

const getToolDisplayName = (toolName?: string) => {
  if (!toolName) return '工具调用'
  if (toolName.includes('skill_list')) return '技能查找'
  if (toolName.includes('skill_run')) return '技能使用'
  if (toolName.includes('code_run')) return '后台命令'
  if (toolName.includes('file_read')) return '文件读取'
  return toolName
}

const formatToolArgs = (value: unknown) => {
  if (typeof value === 'string') return value
  try {
    return JSON.stringify(value, null, 2)
  } catch {
    return String(value ?? '')
  }
}

const normalizeConversationRows = (items: ConversationLogItem[]): NormalizedConversationLog[] => {
  return items.map((item, index) => {
    const sessionId = item.session_id || item.sessionId || item.id || ''
    const messages = parseConversationMessages(item.content)
    const content = messages.map((message) => message.content).join(' ')
    const createTimeRaw = item.create_time || item.createTime || ''
    const updateTimeRaw = item.update_time || item.updateTime || createTimeRaw
    return {
      id: sessionId || `${item.account || 'conversation'}-${index}`,
      sessionId,
      account: item.account || item.user_account || '',
      title: item.title || '未知对话',
      ip: item.ip || '',
      content,
      contentPreview: buildConversationPreview(messages),
      messages,
      createTimeRaw,
      updateTimeRaw,
      createTimeText: formatBackendTime(createTimeRaw),
      updateTimeText: formatBackendTime(updateTimeRaw),
    }
  })
}

const buildLoginQueryParams = () => {
  const keyword = searchKeyword.value.trim()
  const isIp = /^\d{1,3}(?:\.\d{1,3}){1,3}$/.test(keyword)
  const startDate = dateRange.value?.[0]
  const endDate = dateRange.value?.[1]

  return {
    account: isIp ? undefined : keyword,
    loginip: isIp ? keyword : undefined,
    startTime: startDate ? `${startDate}000000` : undefined,
    endTime: endDate ? `${endDate}235959` : undefined,
  }
}

const buildConversationQueryParams = () => {
  const keyword = searchKeyword.value.trim()
  const isAccountLike = /^[\dA-Za-z_-]{6,}$/.test(keyword)
  const startDate = dateRange.value?.[0]
  const endDate = dateRange.value?.[1]

  return {
    account: isAccountLike ? keyword : undefined,
    startTime: startDate ? `${startDate}000000` : undefined,
    endTime: endDate ? `${endDate}235959` : undefined,
  }
}

const loadLogs = async () => {
  loading.value = true
  try {
    if (isPreviewMode.value) {
      if (activeLogType.value === 'login') {
        loginRows.value = normalizeLoginRows(previewLoginLogs)
      } else {
        conversationRows.value = normalizeConversationRows(previewConversationLogs)
      }
      return
    }
    if (activeLogType.value === 'login') {
      const rows = await getLoginLogs(buildLoginQueryParams())
      loginRows.value = normalizeLoginRows(rows)
    } else {
      const rows = await getConversationLogs(buildConversationQueryParams())
      conversationRows.value = normalizeConversationRows(rows)
    }
  } catch (error) {
    ElMessage.error(error instanceof Error ? error.message : '日志查询失败')
    if (activeLogType.value === 'login') {
      loginRows.value = []
    } else {
      conversationRows.value = []
    }
  } finally {
    loading.value = false
  }
}

const handleLogTypeChange = (type: LogType) => {
  if (activeLogType.value === type) {
    return
  }

  closeConversationDetail()
  activeLogType.value = type
  searchKeyword.value = ''
  dateRange.value = null
  currentPage.value = 1
  void loadLogs()
}

const handleQuerySubmit = () => {
  closeConversationDetail()
  currentPage.value = 1
  void loadLogs()
}

const handleQueryReset = () => {
  closeConversationDetail()
  searchKeyword.value = ''
  dateRange.value = null
  currentPage.value = 1
  void loadLogs()
}

const openConversationDetail = (row: NormalizedConversationLog) => {
  selectedConversation.value = row
  conversationDetailVisible.value = true
}

const closeConversationDetail = () => {
  conversationDetailVisible.value = false
  selectedConversation.value = null
}

const isConversationDetailActive = (row: NormalizedConversationLog) => {
  return conversationDetailVisible.value && selectedConversation.value?.id === row.id
}

watch(activeLogType, async () => {
  await nextTick()
  updateToggleIndicator()
})

onMounted(async () => {
  await nextTick()
  updateToggleIndicator()
  if (typeof ResizeObserver !== 'undefined' && toggleTrackRef.value) {
    resizeObserver = new ResizeObserver(() => {
      updateToggleIndicator()
    })
    resizeObserver.observe(toggleTrackRef.value)
  }
  void loadLogs()
})

onUnmounted(() => {
  resizeObserver?.disconnect()
  resizeObserver = null
})
</script>

<style scoped>
.log-query-page {
  width: 100%;
  height: 100vh;
  height: 100dvh;
  min-height: 0;
  display: flex;
  flex-direction: column;
  gap: 20px;
  padding: 24px 28px 14px;
  color: var(--fg-text-main, var(--app-text));
  background: var(--fg-canvas-bg, var(--app-bg));
  background-image: var(--fg-bg-ambient, var(--app-bg-gradient));
  overflow: hidden;
  font-family:
    -apple-system,
    BlinkMacSystemFont,
    'SF Pro Text',
    'PingFang SC',
    'Helvetica Neue',
    sans-serif;
}

.log-query-page--embedded {
  height: 100%;
  flex: 1 1 auto;
  min-height: 0;
  padding: 24px 28px 14px;
  background: transparent;
  background-image: none;
}

/* ==================== 顶部标题与操作栏（位于白色面板外上方） ==================== */
.apple-page-header {
  flex: 0 0 auto;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px 16px;
  flex-wrap: wrap;
}

.log-workspace {
  width: 100%;
  min-height: 0;
  flex: 1 1 auto;
  display: flex;
  gap: 14px;
  overflow: visible;
}

/* ==================== 列表白色玻璃面板（铺满剩余高度并与左侧导航底部对齐） ==================== */
.apple-panel {
  --login-cols: minmax(130px, 0.9fr) minmax(165px, 1.15fr) minmax(150px, 1fr) minmax(185px, 1.15fr);
  --conv-cols: minmax(210px, 1.7fr) minmax(145px, 1fr) 170px 84px;
  min-width: 0;
  min-height: 0;
  height: 100%;
  flex: 1 1 0;
  display: flex;
  flex-direction: column;
  border-radius: 26px;
  border: 1px solid var(--fg-sidebar-border, var(--app-border));
  background: var(--fg-glass-strong, rgba(255, 255, 255, 0.88));
  box-shadow:
    0 6px 20px rgba(30, 64, 175, 0.06),
    0 1px 4px rgba(15, 23, 42, 0.03);
  backdrop-filter: blur(24px) saturate(160%);
  -webkit-backdrop-filter: blur(24px) saturate(160%);
  isolation: isolate;
  overflow: hidden;
}

.apple-header-left {
  display: flex;
  align-items: center;
  gap: 14px;
  min-width: 0;
  flex-wrap: wrap;
}

.apple-title-group {
  display: flex;
  align-items: center;
  gap: 10px;
  min-width: 0;
}

.apple-back-btn {
  display: inline-flex;
  align-items: center;
  gap: 3px;
  height: 34px;
  padding: 0 10px 0 6px;
  border: 0;
  border-radius: 999px;
  background: transparent;
  color: var(--fg-accent, #2563eb);
  font: inherit;
  font-size: 14px;
  font-weight: 600;
  cursor: pointer;
  transition: background-color 150ms ease;
}

.apple-back-btn:hover {
  background: var(--fg-accent-soft);
}

.apple-page-header h1 {
  margin: 0;
  font-size: 24px;
  font-weight: 800;
  letter-spacing: -0.02em;
  line-height: 1.2;
  color: var(--fg-text-main);
  white-space: nowrap;
}

.apple-header-filters {
  display: flex;
  align-items: center;
  justify-content: flex-end;
  gap: 8px;
  flex-wrap: wrap;
  flex: 1 1 auto;
  min-width: 0;
}

/* ==================== 左侧分段切换 ==================== */
.apple-segmented {
  position: relative;
  display: inline-flex;
  align-items: center;
  height: 36px;
  padding: 3px;
  border-radius: 999px;
  border: 1px solid var(--fg-card-border);
  background: var(--fg-card-bg);
}

.apple-segmented__thumb {
  position: absolute;
  top: 3px;
  bottom: 3px;
  left: 0;
  border-radius: 999px;
  background: var(--fg-glass-strong, #ffffff);
  border: 0.5px solid var(--fg-glass-border-strong);
  box-shadow: 0 2px 6px rgba(15, 23, 42, 0.08);
  pointer-events: none;
  transition:
    transform 260ms cubic-bezier(0.25, 1, 0.5, 1),
    width 240ms cubic-bezier(0.25, 1, 0.5, 1),
    opacity 150ms ease;
}

.apple-segmented__item {
  position: relative;
  z-index: 1;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  height: 28px;
  padding: 0 13px;
  border: 0;
  border-radius: 999px;
  background: transparent;
  color: var(--fg-text-muted);
  font: inherit;
  font-size: 13px;
  font-weight: 500;
  white-space: nowrap;
  cursor: pointer;
  transition: color 160ms ease;
}

.apple-segmented__item:hover {
  color: var(--fg-text-main);
}

.apple-segmented__item.is-active {
  color: var(--fg-text-main);
  font-weight: 650;
}

.apple-search-input {
  width: 185px;
  max-width: 100%;
  flex: 0 1 185px;
}

.apple-date-range {
  width: 248px;
  max-width: 248px;
  flex: 0 0 248px;
}

.log-query-actions {
  display: flex;
  align-items: center;
  gap: 6px;
  flex-shrink: 0;
  white-space: nowrap;
}

.apple-primary-btn {
  height: 36px;
  padding: 0 17px;
  border: 0;
  border-radius: 999px;
  background: var(--fg-accent, #2563eb);
  color: #ffffff;
  font: inherit;
  font-size: 13px;
  font-weight: 600;
  cursor: pointer;
  transition:
    opacity 160ms ease,
    transform 160ms cubic-bezier(0.22, 1, 0.36, 1);
}

.apple-primary-btn:hover:not(:disabled) {
  opacity: 0.92;
}

.apple-primary-btn:active:not(:disabled) {
  transform: scale(0.96);
}

.apple-primary-btn:disabled {
  opacity: 0.55;
  cursor: not-allowed;
}

.apple-glass-btn {
  height: 36px;
  padding: 0 15px;
  border-radius: 999px;
  border: 1px solid var(--fg-card-border);
  background: var(--fg-card-bg);
  color: var(--fg-text-main);
  font: inherit;
  font-size: 13px;
  font-weight: 600;
  cursor: pointer;
  transition:
    border-color 160ms ease,
    color 160ms ease,
    background-color 160ms ease,
    transform 160ms cubic-bezier(0.22, 1, 0.36, 1);
}

.apple-glass-btn:hover:not(:disabled) {
  color: var(--fg-accent);
  border-color: var(--fg-glass-border-strong);
  background: var(--fg-card-hover);
}

.apple-glass-btn:active:not(:disabled) {
  transform: scale(0.96);
}

.apple-glass-btn:disabled {
  opacity: 0.55;
  cursor: not-allowed;
}

/* ==================== 列表主体 ==================== */
.apple-panel-body {
  min-height: 0;
  flex: 1 1 auto;
  display: flex;
  flex-direction: column;
  overflow: hidden;
}

.apple-list-scroll {
  min-height: 0;
  flex: 1 1 auto;
  overflow-y: auto;
  overflow-x: hidden;
}

.apple-list-head {
  position: sticky;
  top: 0;
  z-index: 2;
  display: grid;
  align-items: center;
  gap: 14px;
  padding: 15px 22px 13px;
  border-bottom: 1px solid var(--fg-card-border);
  background: var(--fg-glass-strong, #ffffff);
  font-size: 12px;
  font-weight: 650;
  color: var(--fg-text-muted);
}

.apple-list-head--login {
  grid-template-columns: var(--login-cols);
}

.apple-list-head--conv {
  grid-template-columns: var(--conv-cols);
}

.apple-list-head .is-end {
  text-align: right;
}

.apple-log-row {
  position: relative;
  width: 100%;
  display: grid;
  align-items: center;
  gap: 14px;
  padding: 14px 22px;
  border: 0;
  background: transparent;
  text-align: left;
  font: inherit;
  transition: background-color 140ms ease;
}

.apple-log-row:not(:last-child)::after {
  content: '';
  position: absolute;
  left: 22px;
  right: 22px;
  bottom: 0;
  height: 1px;
  background: var(--fg-card-border);
  opacity: 0.7;
}

.apple-log-row--login {
  grid-template-columns: var(--login-cols);
}

.apple-log-row--conv {
  grid-template-columns: var(--conv-cols);
  cursor: pointer;
}

.apple-log-row:hover {
  background: var(--fg-accent-soft);
}

.apple-log-row--conv.is-selected {
  background: var(--fg-accent-soft);
}

.apple-primary-text {
  font-size: 14px;
  font-weight: 650;
  color: var(--fg-text-main);
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.apple-cell-mono {
  font-size: 13px;
  color: var(--fg-text-sub);
  font-variant-numeric: tabular-nums;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.apple-cell-muted {
  color: var(--fg-text-muted);
}

.apple-conv-title-col {
  display: flex;
  flex-direction: column;
  gap: 2px;
  min-width: 0;
}

.apple-conv-preview {
  font-size: 12px;
  color: var(--fg-text-muted);
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.apple-conv-accessory {
  display: inline-flex;
  align-items: center;
  justify-content: flex-end;
  gap: 5px;
  font-size: 13px;
  font-weight: 550;
  color: var(--fg-text-muted);
  font-variant-numeric: tabular-nums;
}

.apple-log-row--conv.is-selected .apple-conv-accessory {
  color: var(--fg-accent);
}

.log-pagination {
  flex: 0 0 auto;
  display: flex;
  justify-content: flex-end;
  padding: 11px 22px;
  border-top: 1px solid var(--fg-card-border);
}

/* ==================== 右侧对话检查器（与面板等高同圆角） ==================== */
.conversation-inspector {
  flex: 0 0 min(480px, 43%);
  min-width: 0;
  min-height: 0;
  height: 100%;
  display: flex;
  flex-direction: column;
  border-radius: 26px;
  border: 1px solid var(--fg-sidebar-border, var(--app-border));
  background: var(--fg-glass-strong, rgba(255, 255, 255, 0.92));
  box-shadow:
    0 6px 20px rgba(30, 64, 175, 0.06),
    0 1px 4px rgba(15, 23, 42, 0.03);
  backdrop-filter: blur(24px) saturate(160%);
  -webkit-backdrop-filter: blur(24px) saturate(160%);
  isolation: isolate;
  overflow: hidden;
}

.inspector-slide-enter-active,
.inspector-slide-leave-active {
  transition:
    opacity 220ms ease,
    transform 260ms cubic-bezier(0.25, 1, 0.5, 1);
}

.inspector-slide-enter-from,
.inspector-slide-leave-to {
  opacity: 0;
  transform: translate3d(18px, 0, 0);
}

.conversation-detail__header {
  flex: 0 0 auto;
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 14px;
  padding: 16px 20px 14px;
  border-bottom: 1px solid var(--fg-card-border);
}

.conversation-detail__title-block {
  min-width: 0;
}

.conversation-detail__header h2 {
  margin: 0;
  overflow: hidden;
  color: var(--fg-text-main);
  font-size: 16px;
  font-weight: 700;
  line-height: 1.3;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.conversation-detail__meta {
  display: flex;
  flex-wrap: wrap;
  gap: 4px 12px;
  margin-top: 4px;
  font-size: 12px;
  color: var(--fg-text-muted);
  font-variant-numeric: tabular-nums;
}

.apple-close-circle {
  flex: 0 0 auto;
  width: 30px;
  height: 30px;
  border: 1px solid var(--fg-card-border);
  border-radius: 50%;
  background: var(--fg-card-bg);
  color: var(--fg-text-muted);
  display: grid;
  place-items: center;
  cursor: pointer;
  transition: background-color 150ms ease, color 150ms ease, border-color 150ms ease;
}

.apple-close-circle:hover {
  border-color: var(--fg-glass-border-strong);
  color: var(--fg-text-main);
}

.conversation-detail__body {
  min-height: 0;
  min-width: 0;
  flex: 1 1 auto;
  display: flex;
  flex-direction: column;
  gap: 12px;
  padding: 16px 18px 22px;
  overflow-x: hidden;
  overflow-y: auto;
}

.apple-bubble-row {
  display: flex;
  width: 100%;
}

.apple-bubble-row--user {
  justify-content: flex-end;
}

.apple-bubble-row--assistant {
  justify-content: flex-start;
}

.apple-bubble {
  max-width: 88%;
  min-width: 0;
  padding: 11px 15px;
  border-radius: 18px;
  font-size: 13.5px;
  line-height: 1.6;
  overflow: hidden;
}

.apple-bubble-row--user .apple-bubble {
  border-bottom-right-radius: 5px;
  background: var(--fg-user-bubble);
  color: #ffffff;
  box-shadow: var(--fg-user-bubble-shadow);
}

.apple-bubble-row--assistant .apple-bubble {
  border-bottom-left-radius: 5px;
  background: var(--fg-card-bg);
  border: 1px solid var(--fg-card-border);
  color: var(--fg-text-main);
}

.apple-bubble__content {
  min-width: 0;
  max-width: 100%;
  white-space: pre-wrap;
  word-break: break-word;
  overflow-wrap: anywhere;
}

.apple-bubble__content.markdown-body {
  white-space: normal;
}

.apple-bubble__content :deep(p) {
  margin: 0 0 8px;
}

.apple-bubble__content :deep(p:last-child) {
  margin-bottom: 0;
}

.apple-bubble-row--user .apple-bubble__content :deep(a) {
  color: #ffffff;
  text-decoration: underline;
}

.apple-bubble__content :deep(pre) {
  max-width: 100%;
  overflow-x: hidden;
  padding: 10px 12px;
  border-radius: 10px;
  background: var(--app-panel-muted);
  white-space: pre-wrap;
  word-break: break-word;
  overflow-wrap: anywhere;
}

.apple-bubble__content :deep(code) {
  word-break: break-word;
  overflow-wrap: anywhere;
}

.apple-bubble__content :deep(table) {
  width: 100%;
  max-width: 100%;
  table-layout: fixed;
  border-collapse: collapse;
}

.apple-bubble__content :deep(th),
.apple-bubble__content :deep(td) {
  padding: 6px 8px;
  border: 1px solid var(--fg-card-border);
  word-break: break-word;
  overflow-wrap: anywhere;
}

.apple-insight-group {
  display: grid;
  gap: 6px;
  margin-bottom: 10px;
}

.apple-disclosure {
  border-radius: 12px;
  background: var(--fg-glass-strong);
  border: 1px solid var(--fg-card-border);
  overflow: hidden;
}

.apple-disclosure summary {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
  padding: 7px 11px;
  cursor: pointer;
  list-style: none;
  font-size: 12.5px;
  font-weight: 600;
  color: var(--fg-text-main);
}

.apple-disclosure summary::-webkit-details-marker {
  display: none;
}

.apple-disclosure summary em {
  font-style: normal;
  font-size: 12px;
  font-weight: 500;
  color: var(--fg-accent);
}

.apple-disclosure__body {
  padding: 9px 11px;
  border-top: 1px solid var(--fg-card-border);
  font-size: 13px;
  color: var(--fg-text-sub);
  word-break: break-word;
  overflow-wrap: anywhere;
}

.apple-disclosure__body :deep(pre),
.conversation-tool-args pre {
  max-width: 100%;
  margin: 6px 0 0;
  padding: 8px 10px;
  border-radius: 8px;
  background: var(--app-panel-muted);
  white-space: pre-wrap;
  word-break: break-word;
  overflow-wrap: anywhere;
}

.conversation-tool-args,
.conversation-tool-result {
  display: grid;
  gap: 6px;
}

.conversation-tool-result {
  margin-top: 8px;
  padding-top: 8px;
  border-top: 1px solid var(--fg-card-border);
}

.conversation-tool-args strong,
.conversation-tool-result strong {
  font-size: 12px;
  font-weight: 600;
  color: var(--fg-text-muted);
}

/* ==================== 骨架屏 & 空状态 ==================== */
.apple-empty-state {
  flex: 1 1 auto;
  min-height: 240px;
  display: grid;
  place-items: center;
  font-size: 14px;
  color: var(--fg-text-muted);
}

.apple-list-skeleton__row {
  display: flex;
  align-items: center;
  gap: 16px;
  padding: 15px 22px;
  border-bottom: 1px solid var(--fg-card-border);
}

.apple-list-skeleton__row:last-child {
  border-bottom: 0;
}

.apple-list-skeleton__line {
  flex: 1;
  height: 12px;
  border-radius: 6px;
  background: var(--fg-accent-soft);
}

.apple-list-skeleton__line--short {
  flex: 0.55;
}

@media (max-width: 1160px) {
  .apple-header-filters {
    flex: 1 1 100%;
    justify-content: flex-start;
  }
}

@media (max-width: 1080px) {
  .conversation-inspector {
    position: fixed;
    top: 14px;
    right: 14px;
    bottom: 14px;
    height: auto;
    width: min(520px, calc(100vw - 28px));
    z-index: 60;
    box-shadow: 0 24px 56px rgba(0, 0, 0, 0.28);
  }
}

@media (max-width: 980px) {
  .log-query-page {
    height: auto;
    overflow-y: auto;
  }

  .log-workspace,
  .apple-panel {
    height: auto;
  }

  .apple-list-head {
    display: none;
  }

  .apple-log-row--login,
  .apple-log-row--conv {
    grid-template-columns: 1fr auto;
    gap: 6px 12px;
    padding: 14px 16px;
  }

  .apple-log-row--login > span:nth-child(2),
  .apple-log-row--login > span:nth-child(3),
  .apple-log-row--login > span:nth-child(4),
  .apple-log-row--conv > span:nth-child(2),
  .apple-log-row--conv > span:nth-child(3) {
    grid-column: 1 / -1;
  }
}

@media (max-width: 720px) {
  .log-query-page,
  .log-query-page--embedded {
    gap: 16px;
    padding: 16px 14px 24px;
  }

  .apple-search-input {
    width: 100%;
    flex: 1 1 100%;
  }

  .log-query-actions {
    width: 100%;
    justify-content: flex-end;
  }
}

@media (prefers-reduced-motion: reduce) {
  .apple-back-btn,
  .apple-segmented__thumb,
  .apple-segmented__item,
  .apple-primary-btn,
  .apple-glass-btn,
  .apple-log-row,
  .apple-close-circle,
  .inspector-slide-enter-active,
  .inspector-slide-leave-active {
    transition: none;
  }
}
</style>

<style>
.log-query-page .apple-search-input .el-input__wrapper,
.log-query-page .apple-date-range.el-range-editor.el-input__wrapper {
  --el-input-text-color: var(--fg-text-main);
  --el-input-placeholder-color: var(--fg-text-muted);
  --el-input-icon-color: var(--fg-text-muted);
  --el-input-clear-hover-color: var(--fg-text-main);
  height: 36px;
  border-radius: 999px;
  background: var(--fg-card-bg);
  box-shadow: 0 0 0 1px var(--fg-card-border) inset;
  transition: box-shadow 180ms ease, background-color 180ms ease;
}

.log-query-page .apple-search-input .el-input__wrapper {
  padding: 0 14px;
}

.log-query-page .apple-date-range.el-range-editor.el-input__wrapper {
  --el-date-editor-daterange-width: 248px;
  width: 248px !important;
  max-width: 100% !important;
  flex: 0 0 248px !important;
  padding: 0 11px;
}

.log-query-page .apple-date-range .el-range-input {
  min-width: 0;
  font-size: 12.5px;
  font-variant-numeric: tabular-nums;
  color: var(--fg-text-main);
}

.log-query-page .apple-date-range .el-range-separator {
  flex: 0 0 auto;
  padding: 0 4px;
  font-size: 12px;
  color: var(--fg-text-muted);
}

.log-query-page .apple-date-range .el-range__close-icon {
  flex: 0 0 auto;
}

@media (max-width: 720px) {
  .log-query-page .apple-date-range.el-range-editor.el-input__wrapper {
    width: 100% !important;
    flex: 1 1 100% !important;
  }
}

.log-query-page .apple-search-input .el-input__wrapper.is-focus,
.log-query-page .apple-date-range.el-range-editor.el-input__wrapper.is-active {
  background: var(--fg-glass-strong);
  box-shadow:
    0 0 0 1px var(--fg-accent) inset,
    0 0 0 3px var(--fg-accent-soft);
}

.log-query-page .log-pagination .el-pagination {
  --el-pagination-button-bg-color: var(--fg-card-bg);
  --el-pagination-hover-color: var(--fg-accent);
  --el-pagination-text-color: var(--fg-text-muted);
  --el-pagination-button-color: var(--fg-text-sub);
}

.log-query-page .log-pagination .el-pagination.is-background .btn-prev,
.log-query-page .log-pagination .el-pagination.is-background .btn-next,
.log-query-page .log-pagination .el-pagination.is-background .el-pager li {
  border-radius: 999px;
}

.log-query-page .log-pagination .el-pagination.is-background .el-pager li.is-active {
  background-color: var(--fg-accent);
  color: #ffffff;
}

:root[data-theme='dark'] .log-query-page .apple-panel,
:root.dark .log-query-page .apple-panel,
:root[data-theme='dark'] .log-query-page .conversation-inspector,
:root.dark .log-query-page .conversation-inspector {
  background: var(--fg-glass-bg);
  box-shadow: 0 8px 22px rgba(0, 0, 0, 0.28);
}

:root[data-theme='dark'] .log-query-page .apple-segmented__thumb,
:root.dark .log-query-page .apple-segmented__thumb {
  background: rgba(59, 130, 246, 0.22);
  border-color: rgba(96, 165, 250, 0.36);
  box-shadow: 0 4px 12px rgba(0, 0, 0, 0.28);
}

:root[data-theme='dark'] .log-query-page .apple-primary-btn,
:root.dark .log-query-page .apple-primary-btn,
:root[data-theme='dark'] .log-query-page .log-pagination .el-pagination.is-background .el-pager li.is-active,
:root.dark .log-query-page .log-pagination .el-pagination.is-background .el-pager li.is-active {
  color: #0b1533;
}
</style>
