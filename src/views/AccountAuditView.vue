<template>
  <div class="account-audit-page" :class="{ 'account-audit-page--embedded': props.embedded }">
    <header class="apple-page-header">
      <div class="apple-header-left">
        <div class="apple-title-group">
          <button v-if="!props.embedded" class="apple-back-btn" type="button" @click="goBack">
            <svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
              <polyline points="15 18 9 12 15 6" />
            </svg>
            <span>返回</span>
          </button>
          <h1>账号审核</h1>
        </div>

        <div ref="segmentTrackRef" class="apple-segmented" role="tablist" aria-label="审核状态筛选">
          <span
            class="apple-segmented__thumb"
            :style="thumbStyle"
            aria-hidden="true"
          ></span>
          <button
            v-for="tab in statusTabs"
            :key="tab.value"
            :ref="(el) => setTabRef(tab.value, el)"
            type="button"
            role="tab"
            class="apple-segmented__item"
            :class="{ 'is-active': statusFilter === tab.value }"
            :aria-selected="statusFilter === tab.value"
            @click="statusFilter = tab.value"
          >
            <span>{{ tab.label }}</span>
          </button>
        </div>
      </div>

      <div class="apple-toolbar-actions">
        <div class="apple-search-group">
          <el-input
            v-model="keyword"
            class="apple-search-input"
            clearable
            placeholder="搜索姓名、账号、手机号或单位"
            @keyup.enter="handleSearch"
            @clear="handleSearch"
          />
          <button
            type="button"
            class="apple-primary-btn"
            @click="handleSearch"
          >
            搜索
          </button>
        </div>

        <UsageThemeToggle v-if="!props.embedded" />
      </div>
    </header>

    <main class="apple-panel">
      <div class="apple-panel-body">
        <div v-if="loading" class="apple-list-skeleton" aria-busy="true" aria-label="账号列表加载中">
          <div v-for="idx in 6" :key="`audit-skeleton-${idx}`" class="apple-list-skeleton__row">
            <span class="apple-list-skeleton__line apple-list-skeleton__line--short"></span>
            <span class="apple-list-skeleton__line"></span>
            <span class="apple-list-skeleton__line apple-list-skeleton__line--short"></span>
            <span class="apple-list-skeleton__line"></span>
            <span class="apple-list-skeleton__line apple-list-skeleton__line--short"></span>
          </div>
        </div>

        <div v-else-if="filteredUsers.length === 0" class="apple-empty-state">
          暂无匹配用户
        </div>

        <div v-else class="apple-list-scroll" role="list">
          <div class="apple-list-head" aria-hidden="true">
            <span>姓名</span>
            <span>账号</span>
            <span>手机号</span>
            <span>单位与部门</span>
            <span class="is-center">状态</span>
            <span class="is-center">操作</span>
          </div>

          <div
            v-for="row in filteredUsers"
            :key="row.id"
            class="apple-audit-row"
            role="listitem"
          >
            <div class="apple-primary-text" :title="row.name || ''">
              {{ row.name || '未填写姓名' }}
            </div>

            <div class="apple-cell-mono" :title="row.idCard || ''">
              {{ row.idCard || '-' }}
            </div>

            <div class="apple-cell-mono apple-cell-muted" :title="row.phone || ''">
              {{ row.phone || '-' }}
            </div>

            <div class="apple-cell-org">
              <span class="apple-org-primary" :title="row.company || ''">{{ row.company || '-' }}</span>
              <span v-if="row.department" class="apple-org-secondary" :title="row.department">{{ row.department }}</span>
            </div>

            <div class="apple-cell-status">
              <span class="apple-dot" :class="`apple-dot--${getStatusTone(row.shzt)}`" aria-hidden="true"></span>
              <span class="apple-status-label">{{ getStatusText(row.shzt) }}</span>
            </div>

            <div class="apple-cell-actions">
              <template v-if="row.shzt !== '01'">
                <button
                  type="button"
                  class="apple-action-approve"
                  :disabled="isUserSubmitting(row.id)"
                  @click="approveUser(row)"
                >
                  {{ isSubmitting(row.id, '01') ? '处理中' : '审核' }}
                </button>
                <button
                  v-if="row.shzt === '00'"
                  type="button"
                  class="apple-action-reject"
                  :disabled="isUserSubmitting(row.id)"
                  @click="rejectUser(row)"
                >
                  {{ isSubmitting(row.id, '02') ? '处理中' : '拒绝' }}
                </button>
              </template>
              <span v-else class="apple-action-dash">—</span>
            </div>
          </div>
        </div>
      </div>
    </main>
  </div>
</template>

<script setup lang="ts">
import {
  computed,
  nextTick,
  onMounted,
  onUnmounted,
  ref,
  watch,
  type ComponentPublicInstance,
} from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { ElInput, ElMessage, ElMessageBox } from 'element-plus'
import { userAuditApi, type AuditStatus, type AuditUser } from '@/api/userAudit'
import UsageThemeToggle from '@/components/usage/UsageThemeToggle.vue'
import { ADMIN_PREVIEW_ENABLED, previewAuditUsers } from '@/utils/adminPreview'
import { isAdminAccount } from '@/utils/auth'

const props = withDefaults(defineProps<{ embedded?: boolean; preview?: boolean }>(), {
  embedded: false,
  preview: false,
})
const route = useRoute()
const router = useRouter()
const isPreviewMode = computed(
  () =>
    props.preview ||
    (ADMIN_PREVIEW_ENABLED && route.query.demo === '1' && !isAdminAccount()),
)
const users = ref<AuditUser[]>([])
const loading = ref(false)
const keyword = ref('')
const appliedKeyword = ref('')
const statusFilter = ref<AuditStatus | 'all'>('all')
const submitting = ref<Record<string, '01' | '02' | undefined>>({})

const segmentTrackRef = ref<HTMLElement | null>(null)
const tabRefs = new Map<AuditStatus | 'all', HTMLButtonElement>()
const thumbStyle = ref<{ width: string; transform: string; opacity: number }>({
  width: '0px',
  transform: 'translate3d(0, 0, 0)',
  opacity: 0,
})
let resizeObserver: ResizeObserver | null = null

const setTabRef = (key: AuditStatus | 'all', el: Element | ComponentPublicInstance | null) => {
  if (el instanceof HTMLButtonElement) {
    tabRefs.set(key, el)
  } else {
    tabRefs.delete(key)
  }
}

const updateThumb = () => {
  const activeEl = tabRefs.get(statusFilter.value)
  if (!activeEl) return
  thumbStyle.value = {
    width: `${activeEl.offsetWidth}px`,
    transform: `translate3d(${activeEl.offsetLeft}px, 0, 0)`,
    opacity: 1,
  }
}

const handleSearch = () => {
  appliedKeyword.value = keyword.value.trim().toLowerCase()
}

const filteredUsers = computed(() => {
  return users.value.filter((user) => {
    const matchStatus = statusFilter.value === 'all' || user.shzt === statusFilter.value
    const haystack = [user.name, user.idCard, user.phone, user.company, user.department]
      .filter(Boolean)
      .join(' ')
      .toLowerCase()

    return matchStatus && (!appliedKeyword.value || haystack.includes(appliedKeyword.value))
  })
})

const statusTabs = [
  { value: 'all' as const, label: '全部' },
  { value: '00' as const, label: '未审核' },
  { value: '01' as const, label: '已审核' },
  { value: '02' as const, label: '审核拒绝' },
]

const getSubmitKey = (id: string | number) => String(id)

const isSubmitting = (id: string | number, status: '01' | '02') =>
  submitting.value[getSubmitKey(id)] === status

const isUserSubmitting = (id: string | number) => !!submitting.value[getSubmitKey(id)]

const getStatusText = (status?: AuditStatus) => {
  if (status === '01') return '已审核'
  if (status === '02') return '审核拒绝'
  return '未审核'
}

const getStatusTone = (status?: AuditStatus) => {
  if (status === '01') return 'approved'
  if (status === '02') return 'rejected'
  return 'pending'
}

const loadUsers = async () => {
  loading.value = true
  try {
    if (isPreviewMode.value) {
      users.value = previewAuditUsers.map((item) => ({ ...item }))
      return
    }
    users.value = await userAuditApi.getAllUsers()
  } catch (error) {
    ElMessage.error(error instanceof Error ? error.message : '用户列表加载失败')
  } finally {
    loading.value = false
  }
}

const updateUserStatus = async (user: AuditUser, status: '01' | '02') => {
  const key = getSubmitKey(user.id)
  submitting.value[key] = status

  try {
    if (!isPreviewMode.value) {
      await userAuditApi.updateStatus(user.id, status)
    }
    user.shzt = status
    ElMessage.success(status === '01' ? '审核已通过' : '已拒绝该账号')
  } catch (error) {
    ElMessage.error(error instanceof Error ? error.message : '审核操作失败')
  } finally {
    submitting.value[key] = undefined
  }
}

const approveUser = async (user: AuditUser) => {
  await updateUserStatus(user, '01')
}

const rejectUser = async (user: AuditUser) => {
  try {
    await ElMessageBox.confirm(
      `确认拒绝账号「${user.name || user.idCard || user.id}」？`,
      '审核确认',
      {
        confirmButtonText: '拒绝',
        cancelButtonText: '取消',
        type: 'warning',
      },
    )
    await updateUserStatus(user, '02')
  } catch (error) {
    if (error !== 'cancel') {
      ElMessage.error(error instanceof Error ? error.message : '审核操作失败')
    }
  }
}

const goBack = () => {
  void router.push('/')
}

watch(statusFilter, async () => {
  await nextTick()
  updateThumb()
})

onMounted(async () => {
  await nextTick()
  updateThumb()
  if (typeof ResizeObserver !== 'undefined' && segmentTrackRef.value) {
    resizeObserver = new ResizeObserver(() => {
      updateThumb()
    })
    resizeObserver.observe(segmentTrackRef.value)
  }
  void loadUsers()
})

onUnmounted(() => {
  resizeObserver?.disconnect()
  resizeObserver = null
})
</script>

<style scoped>
.account-audit-page {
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

.account-audit-page--embedded {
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

.apple-toolbar-actions {
  display: flex;
  align-items: center;
  justify-content: flex-end;
  gap: 10px;
  flex-wrap: wrap;
  flex: 1 1 auto;
  min-width: 0;
}

/* ==================== 列表白色玻璃面板（铺满剩余高度并与左侧导航底部对齐） ==================== */
.apple-panel {
  --audit-cols: minmax(110px, 0.8fr) minmax(165px, 1.1fr) minmax(125px, 0.85fr) minmax(210px, 1.45fr) 104px 140px;
  width: 100%;
  min-height: 0;
  flex: 1 1 auto;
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

/* ==================== 分段切换 ==================== */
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

.apple-search-group {
  display: flex;
  align-items: center;
  gap: 8px;
}

.apple-search-input {
  width: 230px;
  max-width: 100%;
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
  white-space: nowrap;
  cursor: pointer;
  transition:
    opacity 160ms ease,
    transform 160ms cubic-bezier(0.22, 1, 0.36, 1);
}

.apple-primary-btn:hover {
  opacity: 0.92;
}

.apple-primary-btn:active {
  transform: scale(0.96);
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
  grid-template-columns: var(--audit-cols);
  align-items: center;
  gap: 14px;
  padding: 15px 22px 13px;
  border-bottom: 1px solid var(--fg-card-border);
  background: var(--fg-glass-strong, #ffffff);
  font-size: 12px;
  font-weight: 650;
  color: var(--fg-text-muted);
}

.apple-list-head .is-center {
  text-align: center;
}

.apple-audit-row {
  position: relative;
  display: grid;
  grid-template-columns: var(--audit-cols);
  align-items: center;
  gap: 14px;
  padding: 14px 22px;
  transition: background-color 140ms ease;
}

.apple-audit-row:not(:last-child)::after {
  content: '';
  position: absolute;
  left: 22px;
  right: 22px;
  bottom: 0;
  height: 1px;
  background: var(--fg-card-border);
  opacity: 0.7;
}

.apple-audit-row:hover {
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

.apple-cell-org {
  display: flex;
  flex-direction: column;
  gap: 2px;
  min-width: 0;
}

.apple-org-primary {
  font-size: 13.5px;
  font-weight: 500;
  color: var(--fg-text-main);
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.apple-org-secondary {
  font-size: 12px;
  color: var(--fg-text-muted);
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.apple-cell-status {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 7px;
}

.apple-dot {
  width: 7px;
  height: 7px;
  border-radius: 50%;
  flex-shrink: 0;
}

.apple-dot--approved {
  background: #10b981;
}

.apple-dot--pending {
  background: #f59e0b;
}

.apple-dot--rejected {
  background: #ef4444;
}

.apple-status-label {
  font-size: 13px;
  font-weight: 550;
  color: var(--fg-text-sub);
}

.apple-cell-actions {
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 6px;
}

.apple-action-approve,
.apple-action-reject {
  height: 28px;
  padding: 0 12px;
  border: 0;
  border-radius: 999px;
  font: inherit;
  font-size: 12.5px;
  font-weight: 600;
  cursor: pointer;
  transition:
    background-color 150ms ease,
    color 150ms ease,
    transform 150ms cubic-bezier(0.22, 1, 0.36, 1);
}

.apple-action-approve:active:not(:disabled),
.apple-action-reject:active:not(:disabled) {
  transform: scale(0.95);
}

.apple-action-approve:disabled,
.apple-action-reject:disabled {
  opacity: 0.45;
  cursor: not-allowed;
}

.apple-action-approve {
  color: var(--fg-accent);
  background: var(--fg-accent-soft);
}

.apple-action-approve:hover:not(:disabled) {
  color: #ffffff;
  background: var(--fg-accent);
}

.apple-action-reject {
  color: #ef4444;
  background: transparent;
}

.apple-action-reject:hover:not(:disabled) {
  background: rgba(239, 68, 68, 0.12);
}

.apple-action-dash {
  font-size: 14px;
  color: var(--fg-text-muted);
  opacity: 0.55;
}

/* ==================== 骨架屏 & 空状态 ==================== */
.apple-empty-state {
  flex: 1 1 auto;
  min-height: 260px;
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
  flex: 0.6;
}

@media (max-width: 1120px) {
  .apple-toolbar-actions {
    flex: 1 1 100%;
    justify-content: flex-start;
  }
}

@media (max-width: 980px) {
  .account-audit-page {
    height: auto;
    overflow-y: auto;
  }

  .apple-panel {
    height: auto;
  }

  .apple-list-head {
    display: none;
  }

  .apple-audit-row {
    grid-template-columns: 1fr auto;
    gap: 8px 12px;
    padding: 14px 16px;
  }

  .apple-audit-row:not(:last-child)::after {
    left: 16px;
    right: 16px;
  }

  .apple-cell-status {
    justify-content: flex-end;
  }

  .apple-cell-mono,
  .apple-cell-org {
    grid-column: 1 / -1;
  }

  .apple-cell-actions {
    grid-column: 1 / -1;
    justify-content: flex-start;
  }
}

@media (max-width: 720px) {
  .account-audit-page,
  .account-audit-page--embedded {
    gap: 16px;
    padding: 16px 14px 24px;
  }

  .apple-segmented {
    max-width: 100%;
    overflow-x: auto;
  }

  .apple-search-group {
    width: 100%;
  }

  .apple-search-input {
    width: auto;
    flex: 1;
  }
}

@media (prefers-reduced-motion: reduce) {
  .apple-back-btn,
  .apple-segmented__thumb,
  .apple-segmented__item,
  .apple-primary-btn,
  .apple-audit-row,
  .apple-action-approve,
  .apple-action-reject {
    transition: none;
  }
}
</style>

<style>
.account-audit-page .apple-search-input .el-input__wrapper {
  --el-input-text-color: var(--fg-text-main);
  --el-input-placeholder-color: var(--fg-text-muted);
  --el-input-icon-color: var(--fg-text-muted);
  --el-input-clear-hover-color: var(--fg-text-main);
  height: 36px;
  border-radius: 999px;
  padding: 0 14px;
  background: var(--fg-card-bg);
  box-shadow: 0 0 0 1px var(--fg-card-border) inset;
  transition: box-shadow 180ms ease, background-color 180ms ease;
}

.account-audit-page .apple-search-input .el-input__wrapper.is-focus {
  background: var(--fg-glass-strong);
  box-shadow:
    0 0 0 1px var(--fg-accent) inset,
    0 0 0 3px var(--fg-accent-soft);
}

:root[data-theme='dark'] .account-audit-page .apple-panel,
:root.dark .account-audit-page .apple-panel {
  background: var(--fg-glass-bg);
  box-shadow: 0 8px 22px rgba(0, 0, 0, 0.28);
}

:root[data-theme='dark'] .account-audit-page .apple-segmented__thumb,
:root.dark .account-audit-page .apple-segmented__thumb {
  background: rgba(59, 130, 246, 0.22);
  border-color: rgba(96, 165, 250, 0.36);
  box-shadow: 0 4px 12px rgba(0, 0, 0, 0.28);
}

:root[data-theme='dark'] .account-audit-page .apple-primary-btn,
:root.dark .account-audit-page .apple-primary-btn,
:root[data-theme='dark'] .account-audit-page .apple-action-approve:hover:not(:disabled),
:root.dark .account-audit-page .apple-action-approve:hover:not(:disabled) {
  color: #0b1533;
}
</style>
