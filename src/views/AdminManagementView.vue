<script setup lang="ts">
import { computed, ref, type Component } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import AccountAuditView from '@/views/AccountAuditView.vue'
import LogQueryView from '@/views/LogQueryView.vue'
import ModelManagementView from '@/views/ModelManagementView.vue'
import AdminUsageView from '@/views/AdminUsageView.vue'
import ThemeSwitch from '@/components/layout/ThemeSwitch.vue'
import { ADMIN_PREVIEW_ENABLED } from '@/utils/adminPreview'
import { isAdminAccount } from '@/utils/auth'

type AdminSectionId =
  | 'account-audit'
  | 'log-query'
  | 'model-management'
  | 'usage'

interface AdminSection {
  id: AdminSectionId
  label: string
  description: string
  component: Component
  props?: Record<string, unknown>
}

const iconLogo = '/icon.png'
const route = useRoute()
const router = useRouter()
const sidebarCollapsed = ref(false)
const previewMode = computed(
  () => ADMIN_PREVIEW_ENABLED && route.query.demo === '1' && !isAdminAccount(),
)
const demoOnly = computed(
  () => !ADMIN_PREVIEW_ENABLED && route.query.demo === '1' && !isAdminAccount(),
)

const adminSections: AdminSection[] = [
  {
    id: 'usage',
    label: '用量统计',
    description: '查看全体用户使用情况',
    component: AdminUsageView,
  },
  {
    id: 'account-audit',
    label: '账号审核',
    description: '审核注册用户',
    component: AccountAuditView,
    props: { embedded: true },
  },
  {
    id: 'log-query',
    label: '日志查询',
    description: '查询登录与对话日志',
    component: LogQueryView,
    props: { embedded: true },
  },
  {
    id: 'model-management',
    label: '模型管理',
    description: '配置问答可用模型',
    component: ModelManagementView,
    props: { embedded: true },
  },
]

const adminSectionIds = new Set(adminSections.map((section) => section.id))

const resolveSectionId = (value: unknown): AdminSectionId => {
  const id = Array.isArray(value) ? value[0] : value
  if (typeof id === 'string' && adminSectionIds.has(id as AdminSectionId)) {
    return id as AdminSectionId
  }

  return 'account-audit'
}

const activeSectionId = computed(() => resolveSectionId(route.query.section))
const visibleSections = computed(() =>
  demoOnly.value ? adminSections.filter((section) => section.id === 'usage') : adminSections,
)
const activeSection = computed(
  () =>
    visibleSections.value.find((section) => section.id === activeSectionId.value) ||
    visibleSections.value[0]!,
)
const activeSectionProps = computed(() => ({
  ...(activeSection.value.props || {}),
  ...(activeSection.value.id !== 'usage' ? { preview: previewMode.value } : {}),
}))

const toggleSidebar = () => {
  sidebarCollapsed.value = !sidebarCollapsed.value
}

const handleSectionClick = async (id: AdminSectionId) => {
  if (id === activeSectionId.value) {
    return
  }

  await router.replace({
    path: '/admin-management',
    query: {
      section: id,
      ...(route.query.demo === '1' ? { demo: '1' } : {}),
    },
  })
}
</script>

<template>
  <div class="admin-management-page">
    <aside
      class="admin-sidebar"
      :class="{ 'is-collapsed': sidebarCollapsed }"
    >
      <button
        type="button"
        class="admin-sidebar__edge-toggle"
        :title="sidebarCollapsed ? '展开侧边栏' : '收起侧边栏'"
        :aria-label="sidebarCollapsed ? '展开侧边栏' : '收起侧边栏'"
        @click="toggleSidebar"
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
      </button>

      <div class="admin-sidebar__header">
        <div class="admin-sidebar__brand">
          <div class="admin-sidebar__emblem">
            <img :src="iconLogo" alt="南通公安" class="admin-sidebar__emblem-img" />
          </div>
          <div v-if="!sidebarCollapsed" class="admin-sidebar__brand-copy">
            <h1>后台管理</h1>
            <p>管理员控制台</p>
          </div>
        </div>

        <div class="admin-sidebar__mobile-actions">
          <ThemeSwitch />
        </div>
      </div>

      <nav class="admin-sidebar__nav" aria-label="后台管理导航">
        <button
          v-for="section in visibleSections"
          :key="section.id"
          class="admin-nav__item"
          :class="{ 'admin-nav__item--active': activeSection.id === section.id }"
          type="button"
          :title="`${section.label} · ${section.description}`"
          :aria-label="section.label"
          :aria-current="activeSection.id === section.id ? 'page' : undefined"
          @click="handleSectionClick(section.id)"
        >
          <span class="admin-nav__icon" aria-hidden="true">
            <!-- 用量统计 -->
            <svg
              v-if="section.id === 'usage'"
              viewBox="0 0 24 24"
              fill="none"
              stroke="currentColor"
              stroke-width="1.9"
              stroke-linecap="round"
              stroke-linejoin="round"
            >
              <path d="M3 3v18h18" />
              <path d="M7 15l4-4 3 3 5-6" />
              <circle cx="19" cy="8" r="1.5" fill="currentColor" stroke="none" />
            </svg>

            <!-- 账号审核 -->
            <svg
              v-else-if="section.id === 'account-audit'"
              viewBox="0 0 24 24"
              fill="none"
              stroke="currentColor"
              stroke-width="1.9"
              stroke-linecap="round"
              stroke-linejoin="round"
            >
              <path d="M16 21v-2a4 4 0 0 0-4-4H5a4 4 0 0 0-4 4v2" />
              <circle cx="8.5" cy="7" r="4" />
              <polyline points="17 11 19 13 23 9" />
            </svg>

            <!-- 日志查询 -->
            <svg
              v-else-if="section.id === 'log-query'"
              viewBox="0 0 24 24"
              fill="none"
              stroke="currentColor"
              stroke-width="1.9"
              stroke-linecap="round"
              stroke-linejoin="round"
            >
              <path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z" />
              <polyline points="14 2 14 8 20 8" />
              <line x1="8" y1="13" x2="16" y2="13" />
              <line x1="8" y1="17" x2="13" y2="17" />
            </svg>

            <!-- 模型管理 -->
            <svg
              v-else
              viewBox="0 0 24 24"
              fill="none"
              stroke="currentColor"
              stroke-width="1.9"
              stroke-linecap="round"
              stroke-linejoin="round"
            >
              <polygon points="12 2 2 7 12 12 22 7 12 2" />
              <polyline points="2 12 12 17 22 12" />
              <polyline points="2 17 12 22 22 17" />
            </svg>
          </span>

          <span v-if="!sidebarCollapsed" class="admin-nav__label">{{ section.label }}</span>

          <span v-if="!sidebarCollapsed" class="admin-nav__chevron" aria-hidden="true">
            <svg
              viewBox="0 0 24 24"
              fill="none"
              stroke="currentColor"
              stroke-width="2.1"
              stroke-linecap="round"
              stroke-linejoin="round"
            >
              <polyline points="9 18 15 12 9 6" />
            </svg>
          </span>
        </button>
      </nav>

      <footer class="admin-sidebar__footer">
        <span v-if="!sidebarCollapsed" class="admin-sidebar__footer-label">外观主题</span>
        <ThemeSwitch class="admin-sidebar__theme" />
      </footer>
    </aside>

    <main class="admin-management-main">
      <section
        class="admin-management-content"
        :class="{ 'admin-management-content--statistics': activeSectionId === 'usage' }"
      >
        <div :key="activeSection.id" class="admin-view-pane">
          <component
            :is="activeSection.component"
            v-bind="activeSectionProps"
          />
        </div>
      </section>
    </main>
  </div>
</template>

<style scoped>
.admin-management-page {
  position: relative;
  width: 100%;
  height: 100vh;
  height: 100dvh;
  min-height: 0;
  display: flex;
  flex-direction: row;
  color: var(--fg-text-main, var(--app-text));
  background: var(--fg-canvas-bg, var(--app-bg));
  background-image: var(--fg-bg-ambient, var(--app-bg-gradient));
  overflow: hidden;
  transition: color 0.25s ease;
}

/* ==================== 桌面悬浮圆角导航栏 ==================== */
.admin-sidebar {
  position: relative;
  z-index: 20;
  width: 248px;
  height: calc(100vh - 28px);
  height: calc(100dvh - 28px);
  margin: 14px 0 14px 14px;
  padding: 16px 12px 14px;
  border-radius: 26px;
  border: 1px solid var(--fg-sidebar-border, var(--app-border));
  background: rgba(255, 255, 255, 0.92);
  box-shadow: var(--fg-sidebar-shadow, var(--app-shadow));
  display: flex;
  flex-direction: column;
  flex-shrink: 0;
  overflow: visible;
  transition:
    width 0.3s cubic-bezier(0.22, 1, 0.36, 1),
    padding 0.3s cubic-bezier(0.22, 1, 0.36, 1),
    border-color 0.24s ease,
    background-color 0.24s ease;
}

@supports ((backdrop-filter: blur(1px)) or (-webkit-backdrop-filter: blur(1px))) {
  .admin-sidebar {
    background: var(--fg-sidebar-bg);
    backdrop-filter: blur(26px) saturate(165%);
    -webkit-backdrop-filter: blur(26px) saturate(165%);
  }
}

.admin-sidebar.is-collapsed {
  width: 74px;
  padding: 16px 10px 14px;
}

.admin-sidebar__edge-toggle {
  position: absolute;
  right: -13px;
  top: 32px;
  width: 26px;
  height: 26px;
  border-radius: 50%;
  border: 1px solid var(--fg-glass-border-strong, var(--app-border));
  background: var(--fg-glass-strong, #ffffff);
  color: var(--fg-text-sub, var(--app-text));
  display: inline-flex;
  align-items: center;
  justify-content: center;
  cursor: pointer;
  z-index: 30;
  box-shadow: 0 6px 16px rgba(15, 23, 42, 0.12);
  transition:
    transform 0.22s cubic-bezier(0.22, 1, 0.36, 1),
    color 0.18s ease,
    border-color 0.18s ease,
    background-color 0.18s ease;
}

.admin-sidebar__edge-toggle:hover {
  transform: scale(1.08);
  color: var(--fg-accent, var(--app-primary));
  border-color: var(--fg-accent, var(--app-primary));
}

.admin-sidebar__edge-toggle svg {
  transition: transform 0.26s cubic-bezier(0.22, 1, 0.36, 1);
}

.admin-sidebar.is-collapsed .admin-sidebar__edge-toggle svg {
  transform: rotate(180deg);
}

.admin-sidebar__header {
  flex: 0 0 auto;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
  padding: 2px 4px 14px;
  border-bottom: 1px solid var(--fg-glass-border, var(--app-border));
}

.admin-sidebar.is-collapsed .admin-sidebar__header {
  justify-content: center;
  padding: 2px 0 14px;
}

.admin-sidebar__brand {
  display: flex;
  align-items: center;
  gap: 11px;
  min-width: 0;
}

.admin-sidebar__emblem {
  width: 40px;
  height: 40px;
  border-radius: 13px;
  display: flex;
  align-items: center;
  justify-content: center;
  flex-shrink: 0;
  background: transparent;
}

.admin-sidebar__emblem-img {
  width: 36px;
  height: 36px;
  object-fit: contain;
}

.admin-sidebar__brand-copy {
  min-width: 0;
}

.admin-sidebar__brand-copy h1 {
  margin: 0;
  color: var(--fg-text-main, var(--app-text));
  font-size: 18px;
  font-weight: 800;
  letter-spacing: -0.01em;
  line-height: 1.25;
  white-space: nowrap;
}

.admin-sidebar__brand-copy p {
  margin: 2px 0 0;
  color: var(--fg-text-muted, var(--app-text-muted));
  font-size: 11.5px;
  font-weight: 500;
  white-space: nowrap;
}

.admin-sidebar__mobile-actions {
  display: none;
  align-items: center;
  gap: 8px;
  flex-shrink: 0;
}

/* ==================== 导航菜单项 ==================== */
.admin-sidebar__nav {
  width: 100%;
  min-height: 0;
  flex: 1 1 auto;
  display: flex;
  flex-direction: column;
  gap: 6px;
  padding: 2px 0 8px;
  text-align: left;
  overflow-y: auto;
  overflow-x: hidden;
}

.admin-sidebar.is-collapsed .admin-sidebar__nav {
  padding-top: 12px;
  align-items: center;
}

.admin-nav__item {
  position: relative;
  width: 100%;
  height: 46px;
  display: flex;
  align-items: center;
  gap: 10px;
  padding: 0 10px;
  border: 1px solid transparent;
  border-radius: 13px;
  color: var(--fg-text-sub, var(--app-text-muted));
  background: transparent;
  cursor: pointer;
  font: inherit;
  text-align: left;
  transition:
    background-color 0.18s ease,
    border-color 0.18s ease,
    color 0.18s ease,
    box-shadow 0.18s ease,
    transform 0.18s cubic-bezier(0.22, 1, 0.36, 1);
}

.admin-sidebar.is-collapsed .admin-nav__item {
  width: 44px;
  height: 44px;
  padding: 0;
  justify-content: center;
  border-radius: 13px;
}

.admin-nav__item:hover {
  color: var(--fg-text-main, var(--app-text));
  background: rgba(59, 130, 246, 0.08);
  border-color: var(--fg-glass-border, transparent);
}

.admin-nav__item:active {
  transform: scale(0.985);
}

.admin-nav__item--active {
  color: var(--fg-accent, var(--app-primary));
  background: var(--fg-card-hover, rgba(255, 255, 255, 0.94));
  border-color: var(--fg-glass-border-strong, rgba(59, 130, 246, 0.34));
  box-shadow: 0 8px 20px rgba(37, 99, 235, 0.1);
}

.admin-nav__item--active:hover {
  color: var(--fg-accent, var(--app-primary));
  background: var(--fg-card-hover, rgba(255, 255, 255, 0.96));
}

.admin-nav__icon {
  width: 30px;
  height: 30px;
  flex: 0 0 30px;
  border-radius: 9px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  color: var(--fg-accent, var(--app-primary));
  background: var(--fg-accent-soft, rgba(37, 99, 235, 0.1));
  transition:
    background-color 0.2s ease,
    color 0.2s ease,
    box-shadow 0.2s ease,
    transform 0.2s ease;
}

.admin-nav__icon svg {
  width: 16px;
  height: 16px;
}

.admin-nav__item:hover .admin-nav__icon {
  transform: scale(1.04);
}

.admin-nav__item--active .admin-nav__icon {
  color: #ffffff;
  background: linear-gradient(135deg, #2563eb 0%, #0284c7 100%);
  box-shadow: 0 6px 14px rgba(37, 99, 235, 0.28);
}

.admin-nav__label {
  flex: 1 1 auto;
  min-width: 0;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
  font-size: 13.5px;
  font-weight: 600;
  color: inherit;
}

.admin-nav__item--active .admin-nav__label {
  font-weight: 700;
}

.admin-nav__chevron {
  width: 16px;
  height: 16px;
  flex: 0 0 16px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  color: var(--fg-accent, var(--app-primary));
  opacity: 0;
  transform: translate3d(-4px, 0, 0);
  transition:
    opacity 0.18s ease,
    transform 0.18s cubic-bezier(0.22, 1, 0.36, 1);
}

.admin-nav__chevron svg {
  width: 14px;
  height: 14px;
}

.admin-nav__item:hover .admin-nav__chevron {
  opacity: 0.55;
  transform: translate3d(0, 0, 0);
}

.admin-nav__item--active .admin-nav__chevron {
  opacity: 1;
  transform: translate3d(0, 0, 0);
}

/* ==================== 侧边栏底部操作区 ==================== */
.admin-sidebar__footer {
  flex: 0 0 auto;
  margin-top: 8px;
  padding: 12px 6px 2px;
  border-top: 1px solid var(--fg-glass-border, var(--app-border));
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
}

.admin-sidebar.is-collapsed .admin-sidebar__footer {
  justify-content: center;
  padding: 12px 0 2px;
}

.admin-sidebar__footer-label {
  font-size: 12.5px;
  font-weight: 600;
  color: var(--fg-text-muted, var(--app-text-muted));
  white-space: nowrap;
}

.admin-sidebar__theme {
  flex-shrink: 0;
}

/* ==================== 主内容工作区 ==================== */
.admin-management-main {
  position: relative;
  z-index: 10;
  height: 100%;
  min-width: 0;
  min-height: 0;
  flex: 1 1 auto;
  display: flex;
  flex-direction: column;
  overflow: hidden;
}

.admin-management-content {
  width: 100%;
  height: 100%;
  min-width: 0;
  min-height: 0;
  flex: 1 1 auto;
  display: flex;
  flex-direction: column;
  padding: 0;
  overflow: hidden;
}

.admin-management-content--statistics {
  padding: 0;
}

.admin-view-pane {
  width: 100%;
  height: 100%;
  min-width: 0;
  min-height: 0;
  flex: 1 1 auto;
  display: flex;
  flex-direction: column;
  overflow: hidden;
  animation: adminPaneFadeIn 0.18s ease-out both;
}

.admin-management-content :deep(.account-audit-page),
.admin-management-content :deep(.log-query-page),
.admin-management-content :deep(.model-page) {
  width: 100%;
  height: 100%;
  min-height: 0;
  flex: 1 1 auto;
  background: transparent;
  background-image: none;
}

@keyframes adminPaneFadeIn {
  from {
    opacity: 0;
  }
  to {
    opacity: 1;
  }
}

/* ==================== 响应式布局 ==================== */
@media (max-width: 980px) {
  .admin-management-page {
    flex-direction: column;
  }

  .admin-sidebar {
    width: auto;
    height: auto;
    margin: 12px 12px 0;
    padding: 12px 14px;
    border-radius: 20px;
  }

  .admin-sidebar.is-collapsed {
    width: auto;
    padding: 12px 14px;
  }

  .admin-sidebar__edge-toggle,
  .admin-sidebar__footer {
    display: none;
  }

  .admin-sidebar__header {
    padding: 0 0 10px;
  }

  .admin-sidebar__mobile-actions {
    display: flex;
  }

  .admin-sidebar__nav {
    flex-direction: row;
    gap: 8px;
    padding: 10px 0 2px;
    overflow-x: auto;
    overflow-y: hidden;
  }

  .admin-nav__item {
    flex: 0 0 auto;
    width: auto;
    height: 42px;
    padding: 0 12px 0 8px;
  }

  .admin-nav__chevron {
    display: none;
  }

  .admin-management-main {
    height: auto;
  }
}

@media (max-width: 640px) {
  .admin-sidebar {
    margin: 10px 10px 0;
    padding: 10px 12px;
    border-radius: 18px;
  }

  .admin-management-content :deep(.log-query-actions) {
    flex-wrap: wrap;
  }
}

@media (prefers-reduced-motion: reduce) {
  .admin-sidebar,
  .admin-sidebar__edge-toggle,
  .admin-sidebar__edge-toggle svg,
  .admin-nav__item,
  .admin-nav__icon,
  .admin-nav__chevron,
  .admin-view-pane {
    animation: none;
    transition: none;
  }
}
</style>

<style>
:root[data-theme='dark'] .admin-sidebar {
  background: rgba(13, 20, 38, 0.92);
}

:root[data-theme='dark'] .admin-nav__item--active {
  background: rgba(59, 130, 246, 0.16);
  border-color: rgba(96, 165, 250, 0.34);
  color: #60a5fa;
}

@supports ((backdrop-filter: blur(1px)) or (-webkit-backdrop-filter: blur(1px))) {
  :root[data-theme='dark'] .admin-sidebar {
    background: var(--fg-sidebar-bg);
  }
}
</style>
