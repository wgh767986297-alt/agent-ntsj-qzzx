<script setup lang="ts">
import { computed, type Component } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { ElIcon } from 'element-plus'
import {
  Monitor,
  Tickets,
  UserFilled,
} from '@element-plus/icons-vue'
import AccountAuditView from '@/views/AccountAuditView.vue'
import LogQueryView from '@/views/LogQueryView.vue'
import ModelManagementView from '@/views/ModelManagementView.vue'

type AdminSectionId =
  | 'account-audit'
  | 'log-query'
  | 'model-management'

interface AdminSection {
  id: AdminSectionId
  label: string
  description: string
  icon: Component
  component: Component
  props?: Record<string, unknown>
}

const route = useRoute()
const router = useRouter()

const adminSections: AdminSection[] = [
  {
    id: 'account-audit',
    label: '账号审核',
    description: '审核注册用户',
    icon: UserFilled,
    component: AccountAuditView,
    props: { embedded: true },
  },
  {
    id: 'log-query',
    label: '日志查询',
    description: '查询登录与对话日志',
    icon: Tickets,
    component: LogQueryView,
    props: { embedded: true },
  },
  {
    id: 'model-management',
    label: '模型管理',
    description: '配置问答可用模型',
    icon: Monitor,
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
const activeSection = computed(
  () => adminSections.find((section) => section.id === activeSectionId.value) || adminSections[0],
)
const activeSectionProps = computed(() => activeSection.value.props || {})

const handleSectionClick = async (id: AdminSectionId) => {
  if (id === activeSectionId.value) {
    return
  }

  await router.replace({
    path: '/admin-management',
    query: { section: id },
  })
}
</script>

<template>
  <div class="admin-management-page">
    <aside class="admin-management-sidebar">
      <div class="admin-management-brand">
        <div>
          <h1>后台管理</h1>
          <p>管理员工作台</p>
        </div>
      </div>

      <nav class="admin-management-nav" aria-label="后台管理导航">
        <button
          v-for="section in adminSections"
          :key="section.id"
          class="admin-management-nav__item"
          :class="{ 'admin-management-nav__item--active': activeSectionId === section.id }"
          type="button"
          :aria-current="activeSectionId === section.id ? 'page' : undefined"
          @click="handleSectionClick(section.id)"
        >
          <span class="admin-management-nav__icon">
            <el-icon><component :is="section.icon" /></el-icon>
          </span>
          <span class="admin-management-nav__copy">
            <span class="admin-management-nav__label">{{ section.label }}</span>
            <span class="admin-management-nav__desc">{{ section.description }}</span>
          </span>
        </button>
      </nav>
    </aside>

    <main class="admin-management-main">
      <section
        class="admin-management-content"
        :class="{ 'admin-management-content--statistics': activeSectionId === 'statistics' }"
      >
        <component
          :is="activeSection.component"
          :key="activeSection.id"
          v-bind="activeSectionProps"
        />
      </section>
    </main>
  </div>
</template>

<style scoped>
.admin-management-page {
  width: 100%;
  height: 100vh;
  height: 100dvh;
  min-height: 0;
  display: grid;
  grid-template-columns: 268px minmax(0, 1fr);
  color: var(--app-text);
  background: var(--app-bg-gradient);
  overflow: hidden;
}

.admin-management-sidebar {
  min-width: 0;
  min-height: 0;
  display: flex;
  flex-direction: column;
  border-right: 1px solid var(--app-border);
  background: var(--app-panel);
}

.admin-management-brand {
  flex: 0 0 auto;
  padding: 26px 18px 18px;
  border-bottom: 1px solid var(--app-border);
}

.admin-management-brand h1 {
  margin: 0;
  color: var(--app-text);
  font-size: 22px;
  font-weight: 800;
  letter-spacing: 0;
  line-height: 1.25;
}

.admin-management-brand p {
  margin: 6px 0 0;
  color: var(--app-text-muted);
  font-size: 13px;
}

.admin-management-nav {
  min-height: 0;
  display: grid;
  align-content: start;
  gap: 8px;
  padding: 14px;
  overflow: auto;
}

.admin-management-nav__item {
  width: 100%;
  min-height: 62px;
  display: flex;
  align-items: center;
  gap: 12px;
  padding: 10px;
  border: 1px solid transparent;
  border-radius: 12px;
  color: var(--app-text-muted);
  background: transparent;
  cursor: pointer;
  font: inherit;
  text-align: left;
  transition:
    background 0.2s ease,
    border-color 0.2s ease,
    color 0.2s ease;
}

.admin-management-nav__item:hover,
.admin-management-nav__item--active {
  color: var(--app-text);
  border-color: var(--app-primary-soft);
  background: var(--app-primary-soft);
}

.admin-management-nav__icon {
  width: 38px;
  height: 38px;
  flex: 0 0 38px;
  display: grid;
  place-items: center;
  border-radius: 12px;
  color: var(--app-primary);
  background: var(--app-panel);
  box-shadow: 0 8px 18px rgba(15, 23, 42, 0.06);
}

.admin-management-nav__copy,
.admin-management-nav__label,
.admin-management-nav__desc {
  display: block;
  min-width: 0;
}

.admin-management-nav__label {
  overflow: hidden;
  color: var(--app-text);
  font-size: 14px;
  font-weight: 760;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.admin-management-nav__desc {
  margin-top: 2px;
  overflow: hidden;
  color: var(--app-text-muted);
  font-size: 12px;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.admin-management-main {
  min-width: 0;
  min-height: 0;
  flex: 1 1 auto;
  display: flex;
  flex-direction: column;
  overflow: hidden;
  background:
    radial-gradient(circle at 8% 8%, rgba(37, 99, 235, 0.12), transparent 30%),
    radial-gradient(circle at 88% 4%, rgba(14, 165, 233, 0.13), transparent 26%),
    linear-gradient(180deg, #f5f9ff 0%, #eef4fb 100%);
}

.admin-management-content {
  min-width: 0;
  min-height: 0;
  flex: 1 1 auto;
  padding: 24px 24px 0 24px;
  /* overflow: auto; */
}

.admin-management-content--statistics {
  padding: 0;
}

.admin-management-content :deep(.account-audit-page),
.admin-management-content :deep(.attachment-upload-page),
.admin-management-content :deep(.statistics-page),
.admin-management-content :deep(.skills-market-page),
.admin-management-content :deep(.log-query-page),
.admin-management-content :deep(.model-page) {
  height: 100%;
  min-height: 0;
  padding: 0;
  color: var(--app-text);
  background: transparent;
}

.admin-management-content :deep(.account-audit-page),
.admin-management-content :deep(.attachment-upload-page),
.admin-management-content :deep(.statistics-page) {
  overflow: auto;
}

.admin-management-content :deep(.skills-market-page),
.admin-management-content :deep(.log-query-page),
.admin-management-content :deep(.model-page) {
  overflow: hidden;
}

.admin-management-content :deep(.audit-header),
.admin-management-content :deep(.audit-panel),
.admin-management-content :deep(.upload-header),
.admin-management-content :deep(.upload-console),
.admin-management-content :deep(.upload-result-panel),
.admin-management-content :deep(.statistics-header),
.admin-management-content :deep(.statistics-toolbar),
.admin-management-content :deep(.statistics-summary),
.admin-management-content :deep(.statistics-grid),
.admin-management-content :deep(.statistics-table-panel),
.admin-management-content :deep(.skills-market-header),
.admin-management-content :deep(.skills-toolbar),
.admin-management-content :deep(.skills-grid),
.admin-management-content :deep(.skills-table-shell),
.admin-management-content :deep(.skills-pagination),
.admin-management-content :deep(.log-query-header),
.admin-management-content :deep(.log-query-toolbar),
.admin-management-content :deep(.log-table-shell),
.admin-management-content :deep(.log-pagination),
.admin-management-content :deep(.model-header),
.admin-management-content :deep(.model-table-shell) {
  max-width: none;
  width: 100%;
}

.admin-management-content :deep(.audit-header),
.admin-management-content :deep(.upload-header),
.admin-management-content :deep(.statistics-header),
.admin-management-content :deep(.skills-market-header),
.admin-management-content :deep(.log-query-header),
.admin-management-content :deep(.model-header) {
  margin-top: 0;
}

.admin-management-content :deep(.audit-panel),
.admin-management-content :deep(.upload-console),
.admin-management-content :deep(.upload-result-panel),
.admin-management-content :deep(.statistics-toolbar),
.admin-management-content :deep(.statistics-summary),
.admin-management-content :deep(.statistics-grid),
.admin-management-content :deep(.statistics-table-panel),
.admin-management-content :deep(.skills-toolbar),
.admin-management-content :deep(.skills-table-shell),
.admin-management-content :deep(.log-query-toolbar),
.admin-management-content :deep(.log-table-shell),
.admin-management-content :deep(.model-table-shell) {
  box-shadow: none;
}

.admin-management-content :deep(.log-query-page--detail-open .log-query-header),
.admin-management-content :deep(.log-query-page--detail-open .log-query-toolbar),
.admin-management-content :deep(.log-query-page--detail-open .log-table-shell),
.admin-management-content :deep(.log-query-page--detail-open .log-pagination) {
  width: calc(100% - var(--detail-panel-width) - 16px);
  margin-left: 0;
  margin-right: auto;
}

@media (max-width: 980px) {
  .admin-management-page {
    grid-template-columns: 1fr;
    grid-template-rows: auto minmax(0, 1fr);
  }

  .admin-management-sidebar {
    border-right: 0;
    border-bottom: 1px solid var(--app-border);
  }

  .admin-management-brand {
    padding: 16px 18px 10px;
  }

  .admin-management-nav {
    grid-auto-flow: column;
    grid-auto-columns: minmax(178px, 1fr);
    padding: 10px 14px 14px;
    overflow-x: auto;
    overflow-y: hidden;
  }

  .admin-management-nav__item {
    min-height: 56px;
  }

  .admin-management-content {
    padding: 18px;
  }

  .admin-management-content--statistics {
    padding: 0;
  }
}

@media (max-width: 640px) {
  .admin-management-content {
    padding: 14px;
  }

  .admin-management-content--statistics {
    padding: 0;
  }

  .admin-management-content :deep(.statistics-actions),
  .admin-management-content :deep(.log-query-actions) {
    flex-wrap: wrap;
  }
}
</style>

<style>
:root[data-theme='dark'] .admin-management-main {
  background:
    radial-gradient(circle at 8% 8%, rgba(37, 99, 235, 0.08), transparent 30%),
    radial-gradient(circle at 88% 4%, rgba(0, 170, 255, 0.07), transparent 26%),
    linear-gradient(180deg, var(--app-bg) 0%, var(--app-panel) 100%);
}
</style>
