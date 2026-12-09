<script setup lang="ts">
import { computed, nextTick, onBeforeUnmount, onMounted, ref, watch } from 'vue'
import { useSidebarStore } from '@/stores/sidebar'
import { useChatStore } from '@/stores/chat'
import {
  ElDrawer,
  ElDropdown,
  ElDropdownItem,
  ElDropdownMenu,
  ElIcon,
  ElPopover,
  ElScrollbar,
  ElTooltip,
} from 'element-plus'
import {
  ChatLineSquare,
  Collection,
  Delete,
  Edit,
  FolderOpened,
  MagicStick,
  MoreFilled,
  Plus,
  DataAnalysis,
  Refresh,
  Setting,
  SwitchButton,
  Tools,
} from '@element-plus/icons-vue'
import type { HistoryItem, NavItem } from '@/types/chat'
import { attachGenieHoverPill } from '@/utils/genieMenu'
import { dismissActionTooltip } from '@/utils/actionTooltip'
import ActionDialog from '@/components/common/ActionDialog.vue'
import ThemeSwitch from '@/components/layout/ThemeSwitch.vue'
const iconLogo = '/icon.png'

interface Props {
  showKnowledgeBase?: boolean
  isKnowledgeBaseActive?: boolean
  isSkillMarketActive?: boolean
  isDrawerOpen?: boolean
  userDisplayName?: string
  userDepartment?: string
  showAdminManagement?: boolean
}

const props = withDefaults(defineProps<Props>(), {
  showKnowledgeBase: false,
  isKnowledgeBaseActive: false,
  isSkillMarketActive: false,
  isDrawerOpen: false,
  userDisplayName: '张警官',
  userDepartment: '刑侦支队',
  showAdminManagement: false,
})

const emit = defineEmits<{
  navClick: [item: NavItem]
  submenuClick: [child: unknown]
  newChat: []
  historyClick: [history: HistoryItem]
  attachmentCenter: []
  knowledgeBase: []
  skillMarket: []
  digitalOfficers: []
  systemSettings: []
  adminManagement: []
  usage: []
  logout: []
}>()

const mobileOpen = defineModel<boolean>('mobileOpen', { default: false })

const sidebarStore = useSidebarStore()
const chatStore = useChatStore()

const navItems = computed<NavItem[]>(() => [])
const historyPopoverVisible = ref(false)
const userMenuVisible = ref(false)
const toggleTipSuspended = ref(false)
const openActionHistoryId = ref<string | null>(null)

const collapsedHistoryListRef = ref<HTMLElement | null>(null)
const userPopoverMenuRef = ref<HTMLElement | null>(null)
const geniePillCleanups = new Map<string, () => void>()

const handleGenieBeforeEnter = (
  key: string,
  contentEl: HTMLElement | null | undefined,
  itemSelector?: string,
) => {
  geniePillCleanups.get(key)?.()
  geniePillCleanups.delete(key)
  if (contentEl && itemSelector) {
    geniePillCleanups.set(key, attachGenieHoverPill(contentEl, itemSelector))
  }
}

const handleGenieBeforeLeave = (key: string) => {
  geniePillCleanups.get(key)?.()
  geniePillCleanups.delete(key)
}

const historyScrollbarRef = ref<InstanceType<typeof ElScrollbar> | null>(null)
const historyPopoverScrollbarRef = ref<InstanceType<typeof ElScrollbar> | null>(null)
const mobileHistoryScrollbarRef = ref<InstanceType<typeof ElScrollbar> | null>(null)

const deleteDialogVisible = ref(false)
const deleteTargetId = ref<string | null>(null)
const renameDialogVisible = ref(false)
const renameTarget = ref<HistoryItem | null>(null)

const isMobileViewport = ref(false)

const syncViewport = () => {
  if (typeof window === 'undefined') return
  isMobileViewport.value = window.innerWidth <= 768
}

onMounted(() => {
  syncViewport()
  window.addEventListener('resize', syncViewport)
})

onBeforeUnmount(() => {
  window.removeEventListener('resize', syncViewport)
  geniePillCleanups.forEach((cleanup) => cleanup())
  geniePillCleanups.clear()
})

const sidebarTooltipProps = {
  placement: 'right',
  trigger: 'hover',
  showAfter: 250,
  popperClass: 'grouped-sidebar-tooltip',
} as const

// 将后端返回的历史时间字符串解析为分组标签（今天 / 昨天 / 前7天 / 更早）
const parseHistoryDateBucket = (dateStr: string): string => {
  if (!dateStr) return '更早'
  if (dateStr.includes('今天') || /^\d{2}:\d{2}/.test(dateStr)) return '今天'
  if (dateStr.includes('昨天')) return '昨天'

  const now = new Date()
  const todayStart = new Date(now.getFullYear(), now.getMonth(), now.getDate()).getTime()
  const dayMs = 24 * 60 * 60 * 1000

  let parsedTime: number | null = null
  const cnMatch = dateStr.match(/^(\d{1,2})月(\d{1,2})日/)
  if (cnMatch) {
    const month = Number(cnMatch[1]) - 1
    const day = Number(cnMatch[2])
    const candidate = new Date(now.getFullYear(), month, day)
    if (candidate.getTime() > now.getTime() + dayMs) {
      candidate.setFullYear(now.getFullYear() - 1)
    }
    parsedTime = candidate.getTime()
  } else {
    const direct = new Date(dateStr)
    if (!Number.isNaN(direct.getTime())) {
      parsedTime = new Date(direct.getFullYear(), direct.getMonth(), direct.getDate()).getTime()
    }
  }

  if (parsedTime === null) return '更早'
  const diffDays = Math.round((todayStart - parsedTime) / dayMs)
  if (diffDays <= 0) return '今天'
  if (diffDays === 1) return '昨天'
  if (diffDays <= 7) return '前7天'
  return '更早'
}

interface HistoryGroup {
  label: string
  items: HistoryItem[]
}

const groupedHistoryList = computed<HistoryGroup[]>(() => {
  const order = ['今天', '昨天', '前7天', '更早']
  const bucketMap = new Map<string, HistoryItem[]>()
  order.forEach((label) => bucketMap.set(label, []))

  for (const item of chatStore.historyList) {
    const bucket = parseHistoryDateBucket(item.date)
    bucketMap.get(bucket)?.push(item)
  }

  return order
    .map((label) => ({
      label,
      items: bucketMap.get(label) || [],
    }))
    .filter((group) => group.items.length > 0)
})

const userAvatarInitial = computed(() => {
  const name = props.userDisplayName.trim()
  return name ? name.slice(0, 1) : '警'
})

const toggleSidebarCollapse = (event: MouseEvent) => {
  toggleTipSuspended.value = true
  const sidebar = (event.currentTarget as HTMLElement).closest('.app-sidebar')
  if (sidebar) dismissActionTooltip(sidebar)
  sidebarStore.toggleCollapse()
}

const loadMoreHistoryWhenNeeded = (scrollbar: InstanceType<typeof ElScrollbar> | null) => {
  const wrapRef = scrollbar?.wrapRef
  if (!wrapRef) return
  const bottomDistance = wrapRef.scrollHeight - wrapRef.scrollTop - wrapRef.clientHeight
  if (bottomDistance < 100 && chatStore.historyHasMore && !chatStore.historyLoadingMore) {
    chatStore.loadMoreHistory()
  }
}

const handleHistoryScroll = () => loadMoreHistoryWhenNeeded(historyScrollbarRef.value)
const handleHistoryPopoverScroll = () => loadMoreHistoryWhenNeeded(historyPopoverScrollbarRef.value)
const handleMobileHistoryScroll = () => loadMoreHistoryWhenNeeded(mobileHistoryScrollbarRef.value)

watch(
  () => [
    chatStore.historyList.length,
    mobileOpen.value,
    sidebarStore.collapsed,
    historyPopoverVisible.value,
  ],
  async () => {
    await nextTick()
    loadMoreHistoryWhenNeeded(historyScrollbarRef.value)
    if (historyPopoverVisible.value) loadMoreHistoryWhenNeeded(historyPopoverScrollbarRef.value)
    if (mobileOpen.value) loadMoreHistoryWhenNeeded(mobileHistoryScrollbarRef.value)
  },
)

const handleNewChat = () => {
  sidebarStore.setActiveNav('new-chat')
  if (isMobileViewport.value) {
    mobileOpen.value = false
  }
  emit('newChat')
}

const handleAttachmentCenter = () => {
  if (isMobileViewport.value) {
    mobileOpen.value = false
  }
  emit('attachmentCenter')
}

const handleKnowledgeBase = () => {
  sidebarStore.setActiveNav('knowledge-base')
  if (isMobileViewport.value) {
    mobileOpen.value = false
  }
  emit('knowledgeBase')
}

const handleSkillMarket = () => {
  sidebarStore.setActiveNav('skill-market')
  if (isMobileViewport.value) {
    mobileOpen.value = false
  }
  emit('skillMarket')
}

const handleHistoryClick = (history: HistoryItem) => {
  historyPopoverVisible.value = false
  openActionHistoryId.value = null
  if (isMobileViewport.value) {
    mobileOpen.value = false
  }
  emit('historyClick', history)
}

const handleRefreshHistory = () => {
  if (chatStore.isHistoryRefreshing) return
  chatStore.refreshHistoryList()
}

const handleRenameClick = (history: HistoryItem) => {
  openActionHistoryId.value = null
  renameTarget.value = history
  renameDialogVisible.value = true
}

const handleRenameConfirm = async (newTitle?: string) => {
  if (renameTarget.value && newTitle && newTitle.trim()) {
    await chatStore.renameHistory(renameTarget.value.id, newTitle.trim())
  }
  renameDialogVisible.value = false
  renameTarget.value = null
}

const handleRenameCancel = () => {
  renameDialogVisible.value = false
  renameTarget.value = null
}

const showDeleteConfirm = (historyId: string) => {
  openActionHistoryId.value = null
  deleteTargetId.value = historyId
  deleteDialogVisible.value = true
}

const handleHistoryAction = (command: unknown, history: HistoryItem) => {
  if (command === 'rename') handleRenameClick(history)
  if (command === 'delete') showDeleteConfirm(history.id)
}

const handleHistoryMenuVisible = (id: string, visible: boolean) => {
  if (visible) openActionHistoryId.value = id
  else if (openActionHistoryId.value === id) openActionHistoryId.value = null
}

const handleDeleteConfirm = async () => {
  if (deleteTargetId.value) {
    await chatStore.deleteHistory(deleteTargetId.value)
  }
  deleteDialogVisible.value = false
  deleteTargetId.value = null
}

const handleDeleteCancel = () => {
  deleteDialogVisible.value = false
  deleteTargetId.value = null
}

const handleUserAction = (action: 'admin' | 'usage' | 'settings' | 'logout') => {
  userMenuVisible.value = false
  if (action === 'admin') emit('adminManagement')
  if (action === 'usage') emit('usage')
  if (action === 'settings') emit('systemSettings')
  if (action === 'logout') emit('logout')
}

defineExpose({
  navItems,
})
</script>

<template>
  <!-- 桌面端浮动磨砂玻璃侧边栏 -->
  <aside
    v-if="!isMobileViewport"
    class="app-sidebar"
    :class="{ 'is-collapsed': sidebarStore.collapsed }"
  >
    <!-- 浮动边缘折叠手柄 -->
    <button
      type="button"
      class="sidebar-edge-toggle symboolic-action tip-bottom"
      :data-tooltip-suspended="toggleTipSuspended ? '' : undefined"
      :aria-label="sidebarStore.collapsed ? '展开侧边栏' : '收起侧边栏'"
      @click="toggleSidebarCollapse"
      @pointerleave="toggleTipSuspended = false"
      @blur="toggleTipSuspended = false"
    >
      <svg
        viewBox="0 0 24 24"
        width="14"
        height="14"
        fill="none"
        stroke="currentColor"
        stroke-width="2.2"
        stroke-linecap="round"
        stroke-linejoin="round"
        aria-hidden="true"
      >
        <polyline points="15 18 9 12 15 6" />
      </svg>
      <span class="symboolic-tip">{{ sidebarStore.collapsed ? '展开侧边栏' : '收起侧边栏' }}</span>
    </button>

    <!-- 品牌抬头 -->
    <div class="sidebar-header symboolic-action tip-bottom" @click="handleNewChat">
      <div class="brand-emblem-shell">
        <img :src="iconLogo" alt="南通公安" class="brand-emblem-img" />
      </div>
      <div v-if="!sidebarStore.collapsed" class="brand-copy">
        <span class="brand-title">南通公安智能体</span>
      </div>
      <span v-if="!sidebarStore.collapsed" class="symboolic-tip">返回新对话工作台</span>
    </div>

    <!-- 主 CTA：斜切光效新对话按钮 -->
    <div class="sidebar-cta-wrap">
      <el-tooltip
        :disabled="!sidebarStore.collapsed"
        content="新建对话"
        v-bind="sidebarTooltipProps"
      >
        <button
          type="button"
          class="btn-new-thought cssbuttons-io"
          :class="{ 'is-collapsed': sidebarStore.collapsed }"
          @click="handleNewChat"
        >
          <span class="btn-new-thought__inner">
            <el-icon class="btn-new-thought__icon"><Plus /></el-icon>
            <span v-if="!sidebarStore.collapsed" class="btn-new-thought__text">新建对话</span>
          </span>
        </button>
      </el-tooltip>
    </div>

    <!-- 空间资源快捷入口 -->
    <div class="sidebar-quick-actions">
      <el-tooltip :disabled="!sidebarStore.collapsed" content="文件柜" v-bind="sidebarTooltipProps">
        <button
          type="button"
          class="my-space-drawer-btn"
          :class="{ 'is-active': isDrawerOpen, 'is-collapsed': sidebarStore.collapsed }"
          @click="handleAttachmentCenter"
        >
          <span class="space-btn-left">
            <span class="space-btn-icon-box">
              <el-icon><FolderOpened /></el-icon>
            </span>
            <span v-if="!sidebarStore.collapsed" class="space-btn-label">文件柜</span>
          </span>
        </button>
      </el-tooltip>

      <el-tooltip
        :disabled="!sidebarStore.collapsed"
        content="技能库"
        v-bind="sidebarTooltipProps"
      >
        <button
          type="button"
          class="my-space-drawer-btn"
          :class="{ 'is-active': isSkillMarketActive, 'is-collapsed': sidebarStore.collapsed }"
          :aria-current="isSkillMarketActive ? 'page' : undefined"
          @click="handleSkillMarket"
        >
          <span class="space-btn-left">
            <span class="space-btn-icon-box"><el-icon><MagicStick /></el-icon></span>
            <span v-if="!sidebarStore.collapsed" class="space-btn-label">技能库</span>
          </span>
        </button>
      </el-tooltip>

      <el-tooltip
        v-if="showKnowledgeBase"
        :disabled="!sidebarStore.collapsed"
        content="知识库管理"
        v-bind="sidebarTooltipProps"
      >
        <button
          type="button"
          class="my-space-drawer-btn my-space-drawer-btn--kb"
          :class="{ 'is-active': isKnowledgeBaseActive, 'is-collapsed': sidebarStore.collapsed }"
          @click="handleKnowledgeBase"
        >
          <span class="space-btn-left">
            <span class="space-btn-icon-box space-btn-icon-box--kb">
              <el-icon><Collection /></el-icon>
            </span>
            <span v-if="!sidebarStore.collapsed" class="space-btn-label">知识库</span>
          </span>
          <span v-if="!sidebarStore.collapsed" class="space-btn-tag">语料</span>
        </button>
      </el-tooltip>
    </div>

    <!-- 展开态：分组对话历史列表 -->
    <div v-if="!sidebarStore.collapsed" class="sidebar-history-section">
      <div class="sidebar-section-bar">
        <span class="sidebar-section-heading">对话记录</span>
        <button
          type="button"
          class="sidebar-refresh-btn symboolic-action tip-right"
          :class="{ 'is-spinning': chatStore.isHistoryRefreshing }"
          aria-label="刷新对话列表"
          @click="handleRefreshHistory"
        >
          <el-icon><Refresh /></el-icon>
          <span class="symboolic-tip">刷新对话列表</span>
        </button>
      </div>

      <el-scrollbar
        ref="historyScrollbarRef"
        class="sidebar-history-scroll"
        @scroll="handleHistoryScroll"
      >
        <template v-if="groupedHistoryList.length > 0">
          <div v-for="group in groupedHistoryList" :key="group.label" class="history-group-block">
            <div class="history-group-title">{{ group.label }}</div>
            <div
              v-for="history in group.items"
              :key="history.id"
              class="nav-item-btn"
              :class="{
                'is-active': history.id === chatStore.currentHistoryId && !isKnowledgeBaseActive,
                'is-processing': chatStore.isHistoryProcessing(history.id),
                'is-menu-open': openActionHistoryId === history.id,
              }"
              @click="handleHistoryClick(history)"
            >
              <span class="history-item-icon" aria-hidden="true"
                ><el-icon><ChatLineSquare /></el-icon
              ></span>
              <span class="nav-item-title">{{ history.title }}</span>

              <div class="nav-item-actions" @click.stop>
                <el-dropdown
                  placement="right-start"
                  trigger="click"
                  :show-arrow="false"
                  popper-class="history-action-popover"
                  @visible-change="handleHistoryMenuVisible(history.id, $event)"
                  @command="handleHistoryAction($event, history)"
                >
                  <button type="button" class="history-more-btn" aria-label="更多操作" @click.stop>
                    <el-icon><MoreFilled /></el-icon>
                  </button>
                  <template #dropdown>
                    <el-dropdown-menu class="history-action-menu">
                      <el-dropdown-item class="history-action-menu__item" command="rename">
                        <el-icon><Edit /></el-icon>
                        <span>重命名</span>
                      </el-dropdown-item>
                      <el-dropdown-item
                        class="history-action-menu__item is-danger"
                        command="delete"
                      >
                        <el-icon><Delete /></el-icon>
                        <span>删除对话</span>
                      </el-dropdown-item>
                    </el-dropdown-menu>
                  </template>
                </el-dropdown>
              </div>
            </div>
          </div>

          <div v-if="chatStore.historyLoadingMore" class="history-load-more-tip">
            加载更多记录...
          </div>
        </template>
        <div v-else class="history-empty-hint">
          <span>暂无历史对话</span>
          <small>点击上方“新建对话”开始研判</small>
        </div>
      </el-scrollbar>
    </div>

    <!-- 收起态：历史列表悬浮弹出入口 -->
    <div v-else class="sidebar-collapsed-history">
      <el-popover
        v-model:visible="historyPopoverVisible"
        placement="right-start"
        :width="284"
        trigger="click"
        transition="genie-menu"
        :show-arrow="false"
        popper-class="history-popover-glass genie-popper genie-dir-right"
        @before-enter="
          handleGenieBeforeEnter('collapsed-history', collapsedHistoryListRef, '.nav-item-btn')
        "
        @before-leave="handleGenieBeforeLeave('collapsed-history')"
      >
        <template #reference>
          <button
            type="button"
            class="collapsed-history-btn symboolic-action"
            aria-label="对话历史"
          >
            <svg
              viewBox="0 0 24 24"
              width="18"
              height="18"
              fill="none"
              stroke="currentColor"
              stroke-width="1.9"
            >
              <path d="M12 8v4l3 3" stroke-linecap="round" stroke-linejoin="round" />
              <path
                d="M3.05 11a9 9 0 1 1 .5 4m-.5 5v-5h5"
                stroke-linecap="round"
                stroke-linejoin="round"
              />
            </svg>
            <span class="symboolic-tip">对话历史</span>
          </button>
        </template>

        <div class="genie-menu-surface">
          <div class="genie-menu-content">
            <div class="popover-history-header">
              <span>对话历史</span>
              <button
                type="button"
                class="sidebar-refresh-btn symboolic-action"
                aria-label="刷新"
                @click="handleRefreshHistory"
              >
                <el-icon><Refresh /></el-icon>
                <span class="symboolic-tip">刷新列表</span>
              </button>
            </div>
            <el-scrollbar
              ref="historyPopoverScrollbarRef"
              max-height="360px"
              @scroll="handleHistoryPopoverScroll"
            >
              <div
                v-if="chatStore.historyList.length > 0"
                ref="collapsedHistoryListRef"
                class="popover-history-list"
              >
                <div
                  v-for="history in chatStore.historyList"
                  :key="history.id"
                  class="nav-item-btn"
                  :class="{
                    'is-active': history.id === chatStore.currentHistoryId,
                    'is-processing': chatStore.isHistoryProcessing(history.id),
                  }"
                  @click="handleHistoryClick(history)"
                >
                  <span class="history-item-icon" aria-hidden="true"
                    ><el-icon><ChatLineSquare /></el-icon
                  ></span>
                  <span class="nav-item-title">{{ history.title }}</span>
                </div>
              </div>
              <div v-else class="history-empty-hint">暂无历史对话</div>
            </el-scrollbar>
          </div>
        </div>
      </el-popover>
    </div>

    <!-- 底部：用户信息栏 -->
    <div class="sidebar-footer sidebar-footer--desktop" :class="{ 'is-collapsed': sidebarStore.collapsed }">
      <el-popover
        v-model:visible="userMenuVisible"
        placement="top-start"
        :width="224"
        trigger="click"
        transition="genie-menu"
        :show-arrow="false"
        popper-class="sidebar-user-popover genie-popper genie-dir-top"
        @before-enter="
          handleGenieBeforeEnter('user-menu', userPopoverMenuRef, '.user-popover-item')
        "
        @before-leave="handleGenieBeforeLeave('user-menu')"
      >
        <template #reference>
          <button
            type="button"
            class="user-profile-badge"
            :class="{ 'is-collapsed': sidebarStore.collapsed }"
            aria-label="打开个人菜单"
          >
            <span class="user-avatar-chip">
              <span>{{ userAvatarInitial }}</span>
              <span class="user-online-dot"></span>
            </span>
            <span v-if="!sidebarStore.collapsed" class="user-profile-meta">
              <span class="user-profile-name">{{ userDisplayName }}</span>
              <span class="user-profile-dept">{{ userDepartment }}</span>
            </span>
          </button>
        </template>

        <div class="genie-menu-surface">
          <div ref="userPopoverMenuRef" class="genie-menu-content user-popover-menu">
            <div class="user-popover-header">
              <span class="user-popover-name">{{ userDisplayName }}</span>
              <span class="user-popover-dept">{{ userDepartment }}</span>
            </div>
            <button type="button" class="user-popover-item" @click="handleUserAction('usage')">
              <el-icon><DataAnalysis /></el-icon>
              <span>我的用量</span>
            </button>
            <button
              v-if="showAdminManagement"
              type="button"
              class="user-popover-item"
              @click="handleUserAction('admin')"
            >
              <el-icon><Tools /></el-icon>
              <span>后台管理</span>
            </button>
            <button type="button" class="user-popover-item" @click="handleUserAction('settings')">
              <el-icon><Setting /></el-icon>
              <span>系统设置</span>
            </button>
            <div class="user-popover-divider"></div>
            <button
              type="button"
              class="user-popover-item is-danger"
              @click="handleUserAction('logout')"
            >
              <el-icon><SwitchButton /></el-icon>
              <span>退出登录</span>
            </button>
          </div>
        </div>
      </el-popover>
      <ThemeSwitch class="sidebar-footer__theme" />
    </div>
  </aside>

  <!-- 移动端抽屉菜单 -->
  <el-drawer
    v-else
    v-model="mobileOpen"
    direction="ltr"
    size="280px"
    :with-header="false"
    class="grouped-sidebar-mobile-drawer"
  >
    <div class="mobile-sidebar-inner">
      <div class="sidebar-header" @click="handleNewChat">
        <div class="brand-emblem-shell">
          <img :src="iconLogo" alt="南通公安" class="brand-emblem-img" />
        </div>
        <div class="brand-copy">
          <span class="brand-title">南通公安智能体</span>
        </div>
      </div>

      <div class="sidebar-cta-wrap">
        <button type="button" class="btn-new-thought cssbuttons-io" @click="handleNewChat">
          <span class="btn-new-thought__inner">
            <el-icon class="btn-new-thought__icon"><Plus /></el-icon>
            <span class="btn-new-thought__text">新建对话</span>
          </span>
        </button>
      </div>

      <div class="sidebar-quick-actions">
        <button
          type="button"
          class="my-space-drawer-btn"
          :class="{ 'is-active': isDrawerOpen }"
          @click="handleAttachmentCenter"
        >
          <span class="space-btn-left">
            <span class="space-btn-icon-box"
              ><el-icon><FolderOpened /></el-icon
            ></span>
            <span class="space-btn-label">文件柜</span>
          </span>
        </button>
        <button
          type="button"
          class="my-space-drawer-btn"
          :class="{ 'is-active': isSkillMarketActive }"
          :aria-current="isSkillMarketActive ? 'page' : undefined"
          @click="handleSkillMarket"
        >
          <span class="space-btn-left">
            <span class="space-btn-icon-box"><el-icon><MagicStick /></el-icon></span>
            <span class="space-btn-label">技能库</span>
          </span>
        </button>
        <button
          v-if="showKnowledgeBase"
          type="button"
          class="my-space-drawer-btn my-space-drawer-btn--kb"
          :class="{ 'is-active': isKnowledgeBaseActive }"
          @click="handleKnowledgeBase"
        >
          <span class="space-btn-left">
            <span class="space-btn-icon-box space-btn-icon-box--kb"
              ><el-icon><Collection /></el-icon
            ></span>
            <span class="space-btn-label">知识库</span>
          </span>
          <span class="space-btn-tag">语料</span>
        </button>
      </div>

      <div class="sidebar-history-section">
        <div class="sidebar-section-bar">
          <span class="sidebar-section-heading">对话记录</span>
          <button type="button" class="sidebar-refresh-btn" @click="handleRefreshHistory">
            <el-icon><Refresh /></el-icon>
          </button>
        </div>
        <el-scrollbar
          ref="mobileHistoryScrollbarRef"
          class="sidebar-history-scroll"
          @scroll="handleMobileHistoryScroll"
        >
          <div v-for="group in groupedHistoryList" :key="group.label" class="history-group-block">
            <div class="history-group-title">{{ group.label }}</div>
            <div
              v-for="history in group.items"
              :key="history.id"
              class="nav-item-btn"
              :class="{
                'is-active': history.id === chatStore.currentHistoryId,
                'is-processing': chatStore.isHistoryProcessing(history.id),
              }"
              @click="handleHistoryClick(history)"
            >
              <span class="history-item-icon" aria-hidden="true"
                ><el-icon><ChatLineSquare /></el-icon
              ></span>
              <span class="nav-item-title">{{ history.title }}</span>
            </div>
          </div>
        </el-scrollbar>
      </div>

      <div class="sidebar-footer">
        <div class="mobile-profile-row">
          <span class="user-avatar-chip" aria-hidden="true">{{ userAvatarInitial }}</span>
          <span class="user-profile-meta">
            <span class="user-profile-name">{{ userDisplayName }}</span>
            <span class="user-profile-dept">{{ userDepartment }}</span>
          </span>
          <ThemeSwitch />
        </div>
        <div class="mobile-user-actions">
          <button type="button" class="user-popover-item" @click="handleUserAction('usage')">
            <el-icon><DataAnalysis /></el-icon>
            <span>我的用量</span>
          </button>
          <button
            v-if="showAdminManagement"
            type="button"
            class="user-popover-item"
            @click="handleUserAction('admin')"
          >
            <el-icon><Tools /></el-icon>
            <span>后台管理</span>
          </button>
          <button type="button" class="user-popover-item" @click="handleUserAction('settings')">
            <el-icon><Setting /></el-icon>
            <span>系统设置</span>
          </button>
          <button
            type="button"
            class="user-popover-item is-danger"
            @click="handleUserAction('logout')"
          >
            <el-icon><SwitchButton /></el-icon>
            <span>退出登录</span>
          </button>
        </div>
      </div>
    </div>
  </el-drawer>

  <ActionDialog
    v-model:visible="deleteDialogVisible"
    type="confirm"
    title="确定要删除这条对话记录吗？"
    description="删除后将无法恢复，请谨慎操作。"
    confirm-text="确认删除"
    cancel-text="取消"
    danger
    @confirm="handleDeleteConfirm"
    @cancel="handleDeleteCancel"
  />

  <ActionDialog
    v-model:visible="renameDialogVisible"
    type="prompt"
    title="重命名对话"
    :input-value="renameTarget?.title || ''"
    input-placeholder="请输入新的对话标题"
    confirm-text="确认修改"
    cancel-text="取消"
    @confirm="handleRenameConfirm"
    @cancel="handleRenameCancel"
  />
</template>

<style scoped src="./GroupedSidebarNav.css"></style>
