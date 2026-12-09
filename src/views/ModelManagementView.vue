<template>
  <div class="model-page" :class="{ 'model-page--embedded': props.embedded }">
    <header class="apple-page-header">
      <div class="apple-header-left">
        <div class="apple-title-group">
          <button v-if="!props.embedded" class="apple-back-btn" type="button" @click="goBack">
            <svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
              <polyline points="15 18 9 12 15 6" />
            </svg>
            <span>返回</span>
          </button>
          <h1>模型管理</h1>
        </div>

        <div ref="tabsTrackRef" class="apple-segmented" role="tablist" aria-label="模型属性筛选">
          <span
            class="apple-segmented__thumb"
            :style="indicatorStyle"
            aria-hidden="true"
          ></span>
          <button
            v-for="tab in filterTabs"
            :key="tab.value"
            :ref="(el) => setTabRef(tab.value, el)"
            type="button"
            role="tab"
            class="apple-segmented__item"
            :class="{ 'is-active': filterMode === tab.value }"
            :aria-selected="filterMode === tab.value"
            @click="filterMode = tab.value"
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
            placeholder="搜索模型名称、标识或接口地址"
            @keyup.enter="handleSearch"
            @clear="handleSearch"
          />
          <button
            type="button"
            class="apple-glass-btn"
            @click="handleSearch"
          >
            搜索
          </button>
        </div>

        <button
          type="button"
          class="apple-primary-btn"
          @click="openCreateDialog"
        >
          新增模型
        </button>

        <UsageThemeToggle v-if="!props.embedded" />
      </div>
    </header>

    <main class="apple-panel">
      <div class="apple-panel-body">
        <div v-if="loading" class="apple-list-skeleton" aria-busy="true" aria-label="模型加载中">
          <div v-for="index in 6" :key="`model-skeleton-${index}`" class="apple-list-skeleton__row">
            <span class="apple-list-skeleton__line apple-list-skeleton__line--short"></span>
            <span class="apple-list-skeleton__line apple-list-skeleton__line--short"></span>
            <span class="apple-list-skeleton__line"></span>
            <span class="apple-list-skeleton__line apple-list-skeleton__line--short"></span>
          </div>
        </div>

        <div v-else-if="filteredModels.length === 0" class="apple-empty-state">
          暂无匹配模型
        </div>

        <div v-else class="apple-list-scroll" role="list">
          <div class="apple-list-head" aria-hidden="true">
            <span>模型名称</span>
            <span>模型标识</span>
            <span>接口地址</span>
            <span>超时与重试</span>
            <span class="is-center">思考模式</span>
            <span class="is-center">仅管理员</span>
            <span class="is-center">操作</span>
          </div>

          <div
            v-for="row in filteredModels"
            :key="row.name"
            class="apple-model-row"
            role="listitem"
          >
            <div class="apple-primary-text" :title="row.name">{{ row.name }}</div>

            <div class="apple-cell-mono" :title="row.model || ''">
              {{ row.model || '-' }}
            </div>

            <div class="apple-cell-mono apple-cell-muted" :title="row.apibase || ''">
              {{ row.apibase || '-' }}
            </div>

            <div class="apple-cell-nums">
              重试 {{ row.max_retries ?? '-' }} · {{ row.connect_timeout ?? '-' }}s / {{ row.read_timeout ?? '-' }}s
            </div>

            <div class="apple-cell-center">
              <span
                class="apple-dot"
                :class="row.enable_thinking ? 'apple-dot--on' : 'apple-dot--off'"
                aria-hidden="true"
              ></span>
              <span class="apple-flag-text">{{ row.enable_thinking ? '开启' : '关闭' }}</span>
            </div>

            <div class="apple-cell-center">
              <span class="apple-flag-text" :class="{ 'apple-flag-text--warn': row.admin }">
                {{ row.admin ? '是' : '否' }}
              </span>
            </div>

            <div class="apple-cell-actions">
              <button
                type="button"
                class="apple-row-action"
                @click="openEditDialog(row)"
              >
                编辑
              </button>
              <button
                type="button"
                class="apple-row-action apple-row-action--danger"
                @click="handleDelete(row)"
              >
                删除
              </button>
            </div>
          </div>
        </div>
      </div>
    </main>

    <el-dialog
      v-model="dialogVisible"
      :title="dialogMode === 'create' ? '新增模型' : '编辑模型'"
      width="560px"
      destroy-on-close
      class="model-dialog"
    >
      <el-form class="model-form" label-position="top" :model="form" @submit.prevent>
        <div class="model-form-pair">
          <el-form-item label="模型名称" required>
            <el-input
              v-model="form.name"
              :disabled="dialogMode === 'edit'"
              placeholder="例如 deepseek-v4"
            />
          </el-form-item>
          <el-form-item label="模型标识" required>
            <el-input v-model="form.model" clearable placeholder="请输入服务端实际 model 字段" />
          </el-form-item>
        </div>

        <el-form-item label="API Key" required>
          <el-input v-model="form.apikey" clearable placeholder="请输入 API Key" />
        </el-form-item>
        <el-form-item label="接口地址" required>
          <el-input v-model="form.apibase" clearable placeholder="模型服务 chat completions 地址" />
        </el-form-item>

        <div class="model-form-grid">
          <el-form-item label="最大重试次数">
            <el-input-number
              v-model="form.max_retries"
              :min="0"
              :max="20"
              controls-position="right"
            />
          </el-form-item>
          <el-form-item label="连接超时（秒）">
            <el-input-number
              v-model="form.connect_timeout"
              :min="0"
              :max="600"
              controls-position="right"
            />
          </el-form-item>
          <el-form-item label="读取超时（秒）">
            <el-input-number
              v-model="form.read_timeout"
              :min="0"
              :max="3600"
              controls-position="right"
            />
          </el-form-item>
        </div>

        <div class="apple-switch-group">
          <div class="apple-switch-row">
            <span>思考模式</span>
            <el-switch v-model="form.enable_thinking" />
          </div>
          <div class="apple-switch-row">
            <span>管理员可见</span>
            <el-switch v-model="form.admin" />
          </div>
        </div>
      </el-form>
      <template #footer>
        <button type="button" class="dialog-cancel-btn" @click="dialogVisible = false">
          取消
        </button>
        <button type="button" class="dialog-save-btn" :disabled="saving" @click="handleSave()">
          {{ saving ? '保存中' : '保存' }}
        </button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import {
  computed,
  nextTick,
  onMounted,
  onUnmounted,
  reactive,
  ref,
  watch,
  type ComponentPublicInstance,
} from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { ElMessage, ElMessageBox } from 'element-plus'
import UsageThemeToggle from '@/components/usage/UsageThemeToggle.vue'
import { ADMIN_PREVIEW_ENABLED, previewModels } from '@/utils/adminPreview'
import { isAdminAccount } from '@/utils/auth'
import {
  deleteModel,
  getModelList,
  saveModel,
  updateModel,
  type ModelConfig,
} from '@/api/modelManagement'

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

type DialogMode = 'create' | 'edit'
type FilterMode = 'all' | 'thinking' | 'admin'

const router = useRouter()
const loading = ref(false)
const saving = ref(false)
const keyword = ref('')
const appliedKeyword = ref('')
const filterMode = ref<FilterMode>('all')
const models = ref<ModelConfig[]>([])
const dialogVisible = ref(false)
const dialogMode = ref<DialogMode>('create')

const tabsTrackRef = ref<HTMLElement | null>(null)
const tabButtonRefs = new Map<FilterMode, HTMLButtonElement>()
const indicatorStyle = ref<{ width: string; transform: string; opacity: number }>({
  width: '0px',
  transform: 'translate3d(0, 0, 0)',
  opacity: 0,
})
let resizeObserver: ResizeObserver | null = null

const setTabRef = (key: FilterMode, el: Element | ComponentPublicInstance | null) => {
  if (el instanceof HTMLButtonElement) {
    tabButtonRefs.set(key, el)
  } else {
    tabButtonRefs.delete(key)
  }
}

const updateTabIndicator = () => {
  const activeEl = tabButtonRefs.get(filterMode.value)
  if (!activeEl) return
  indicatorStyle.value = {
    width: `${activeEl.offsetWidth}px`,
    transform: `translate3d(${activeEl.offsetLeft}px, 0, 0)`,
    opacity: 1,
  }
}

const handleSearch = () => {
  appliedKeyword.value = keyword.value.trim().toLowerCase()
}

const form = reactive<ModelConfig>({
  name: '',
  apikey: '',
  apibase: '',
  model: '',
  max_retries: 3,
  connect_timeout: 10,
  read_timeout: 120,
  enable_thinking: false,
  admin: false,
})

const filterTabs = [
  { value: 'all' as const, label: '全部' },
  { value: 'thinking' as const, label: '思考模式' },
  { value: 'admin' as const, label: '仅管理员' },
]

const filteredModels = computed(() => {
  const text = appliedKeyword.value

  return models.value.filter((item) => {
    if (filterMode.value === 'thinking' && !item.enable_thinking) {
      return false
    }
    if (filterMode.value === 'admin' && !item.admin) {
      return false
    }
    if (!text) return true

    return [item.name, item.model, item.apibase, item.apikey].some((value) =>
      String(value || '')
        .toLowerCase()
        .includes(text),
    )
  })
})

const resetForm = (model?: ModelConfig) => {
  form.name = model?.name || ''
  form.apikey = model?.apikey || ''
  form.apibase = model?.apibase || ''
  form.model = model?.model || ''
  form.max_retries = model?.max_retries ?? 3
  form.connect_timeout = model?.connect_timeout ?? 10
  form.read_timeout = model?.read_timeout ?? 120
  form.enable_thinking = model?.enable_thinking ?? false
  form.admin = Boolean(model?.admin)
}

const goBack = () => {
  void router.push('/')
}

const loadModels = async () => {
  loading.value = true
  try {
    if (isPreviewMode.value) {
      models.value = previewModels.map((item) => ({ ...item }))
      return
    }
    models.value = await getModelList(true)
  } catch (error) {
    models.value = []
    ElMessage.error(error instanceof Error ? error.message : '模型列表加载失败')
  } finally {
    loading.value = false
  }
}

const openCreateDialog = () => {
  dialogMode.value = 'create'
  resetForm()
  dialogVisible.value = true
}

const openEditDialog = (model: ModelConfig) => {
  dialogMode.value = 'edit'
  resetForm(model)
  dialogVisible.value = true
}

const buildPayload = () => ({
  name: form.name.trim(),
  apikey: form.apikey?.trim() || '',
  apibase: form.apibase?.trim() || '',
  model: form.model?.trim() || '',
  max_retries: Number(form.max_retries ?? 0),
  connect_timeout: Number(form.connect_timeout ?? 0),
  read_timeout: Number(form.read_timeout ?? 0),
  enable_thinking: Boolean(form.enable_thinking),
  admin: Boolean(form.admin),
})

const handleSave = async () => {
  const payload = buildPayload()
  if (!payload.name || !payload.apikey || !payload.apibase || !payload.model) {
    ElMessage.warning('请完整填写模型名称、API Key、接口地址和模型标识')
    return
  }

  saving.value = true
  try {
    if (isPreviewMode.value) {
      if (dialogMode.value === 'create') {
        models.value = [...models.value, payload]
      } else {
        models.value = models.value.map((item) => (item.name === payload.name ? payload : item))
      }
      ElMessage.success('模型配置已保存')
      dialogVisible.value = false
      return
    }
    if (dialogMode.value === 'create') {
      await saveModel(payload)
    } else {
      const { name, ...updatePayload } = payload
      await updateModel(name, updatePayload)
    }
    ElMessage.success('模型配置已保存')
    dialogVisible.value = false
    await loadModels()
  } catch (error) {
    ElMessage.error(error instanceof Error ? error.message : '模型保存失败')
  } finally {
    saving.value = false
  }
}

const handleDelete = async (model: ModelConfig) => {
  try {
    await ElMessageBox.confirm(`确定删除模型「${model.name}」吗？`, '删除确认', {
      confirmButtonText: '删除',
      cancelButtonText: '取消',
      type: 'warning',
    })
    if (isPreviewMode.value) {
      models.value = models.value.filter((item) => item.name !== model.name)
      ElMessage.success('模型已删除')
      return
    }
    await deleteModel(model.name)
    ElMessage.success('模型已删除')
    await loadModels()
  } catch (error) {
    if (error !== 'cancel') {
      ElMessage.error(error instanceof Error ? error.message : '模型删除失败')
    }
  }
}

watch(filterMode, async () => {
  await nextTick()
  updateTabIndicator()
})

onMounted(async () => {
  await nextTick()
  updateTabIndicator()
  if (typeof ResizeObserver !== 'undefined' && tabsTrackRef.value) {
    resizeObserver = new ResizeObserver(() => {
      updateTabIndicator()
    })
    resizeObserver.observe(tabsTrackRef.value)
  }
  void loadModels()
})

onUnmounted(() => {
  resizeObserver?.disconnect()
  resizeObserver = null
})
</script>

<style scoped>
.model-page {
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

.model-page--embedded {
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
  --model-cols: minmax(130px, 1fr) minmax(130px, 0.95fr) minmax(200px, 1.6fr) 185px 88px 88px 124px;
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
  width: 220px;
  max-width: 100%;
}

.apple-glass-btn {
  height: 36px;
  padding: 0 16px;
  border-radius: 999px;
  border: 1px solid var(--fg-card-border);
  background: var(--fg-card-bg);
  color: var(--fg-text-main);
  font: inherit;
  font-size: 13px;
  font-weight: 600;
  white-space: nowrap;
  cursor: pointer;
  transition:
    border-color 160ms ease,
    color 160ms ease,
    background-color 160ms ease,
    transform 160ms cubic-bezier(0.22, 1, 0.36, 1);
}

.apple-glass-btn:hover {
  color: var(--fg-accent);
  border-color: var(--fg-glass-border-strong);
  background: var(--fg-card-hover);
}

.apple-glass-btn:active {
  transform: scale(0.96);
}

.apple-primary-btn {
  height: 36px;
  padding: 0 18px;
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
  grid-template-columns: var(--model-cols);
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

.apple-model-row {
  position: relative;
  display: grid;
  grid-template-columns: var(--model-cols);
  align-items: center;
  gap: 14px;
  padding: 15px 22px;
  transition: background-color 140ms ease;
}

.apple-model-row:not(:last-child)::after {
  content: '';
  position: absolute;
  left: 22px;
  right: 22px;
  bottom: 0;
  height: 1px;
  background: var(--fg-card-border);
  opacity: 0.7;
}

.apple-model-row:hover {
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
  font-family: ui-monospace, SFMono-Regular, Menlo, Monaco, Consolas, monospace;
  font-size: 12.5px;
  color: var(--fg-text-sub);
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.apple-cell-muted {
  color: var(--fg-text-muted);
}

.apple-cell-nums {
  font-size: 12.5px;
  color: var(--fg-text-muted);
  font-variant-numeric: tabular-nums;
  white-space: nowrap;
}

.apple-cell-center {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 6px;
}

.apple-dot {
  width: 7px;
  height: 7px;
  border-radius: 50%;
  flex-shrink: 0;
}

.apple-dot--on {
  background: #10b981;
}

.apple-dot--off {
  background: var(--fg-text-muted);
  opacity: 0.4;
}

.apple-flag-text {
  font-size: 13px;
  font-weight: 500;
  color: var(--fg-text-sub);
}

.apple-flag-text--warn {
  color: #d97706;
  font-weight: 600;
}

.apple-cell-actions {
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 4px;
}

.apple-row-action {
  height: 28px;
  padding: 0 11px;
  border: 0;
  border-radius: 999px;
  background: transparent;
  color: var(--fg-accent);
  font: inherit;
  font-size: 12.5px;
  font-weight: 600;
  cursor: pointer;
  transition: background-color 150ms ease;
}

.apple-row-action:hover {
  background: var(--fg-accent-soft);
}

.apple-row-action--danger {
  color: #ef4444;
}

.apple-row-action--danger:hover {
  background: rgba(239, 68, 68, 0.12);
}

/* ==================== 骨架屏 & 空状态 ==================== */
.apple-empty-state {
  flex: 1 1 auto;
  min-height: 260px;
  display: grid;
  place-items: center;
  color: var(--fg-text-muted);
  font-size: 14px;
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

/* ==================== 弹窗表单 ==================== */
.model-form {
  display: flex;
  flex-direction: column;
  gap: 2px;
}

.model-form-pair {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 12px;
}

.model-form-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 12px;
}

.model-form-grid :deep(.el-input-number) {
  width: 100%;
}

.apple-switch-group {
  margin-top: 6px;
  border-radius: 14px;
  border: 1px solid var(--fg-card-border);
  background: var(--fg-card-bg);
  overflow: hidden;
}

.apple-switch-row {
  position: relative;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  padding: 11px 16px;
  font-size: 13.5px;
  font-weight: 550;
  color: var(--fg-text-main);
}

.apple-switch-row:not(:last-child)::after {
  content: '';
  position: absolute;
  left: 16px;
  right: 0;
  bottom: 0;
  height: 1px;
  background: var(--fg-card-border);
}

@media (max-width: 1180px) {
  .apple-toolbar-actions {
    flex: 1 1 100%;
    justify-content: flex-start;
  }
}

@media (max-width: 980px) {
  .model-page {
    height: auto;
    overflow-y: auto;
  }

  .apple-panel {
    height: auto;
  }

  .apple-list-head {
    display: none;
  }

  .apple-model-row {
    grid-template-columns: 1fr auto;
    gap: 8px 12px;
    padding: 14px 16px;
  }

  .apple-model-row:not(:last-child)::after {
    left: 16px;
    right: 16px;
  }

  .apple-cell-mono,
  .apple-cell-nums {
    grid-column: 1 / -1;
  }

  .apple-cell-center,
  .apple-cell-actions {
    justify-content: flex-start;
  }
}

@media (max-width: 760px) {
  .model-page,
  .model-page--embedded {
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

  .model-form-pair,
  .model-form-grid {
    grid-template-columns: 1fr;
  }
}

@media (prefers-reduced-motion: reduce) {
  .apple-back-btn,
  .apple-segmented__thumb,
  .apple-segmented__item,
  .apple-glass-btn,
  .apple-primary-btn,
  .apple-model-row,
  .apple-row-action {
    transition: none;
  }
}
</style>

<style>
.model-page .apple-search-input .el-input__wrapper {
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

.model-page .apple-search-input .el-input__wrapper.is-focus {
  background: var(--fg-glass-strong);
  box-shadow:
    0 0 0 1px var(--fg-accent) inset,
    0 0 0 3px var(--fg-accent-soft);
}

:root[data-theme='dark'] .model-page .apple-panel,
:root.dark .model-page .apple-panel {
  background: var(--fg-glass-bg);
  box-shadow: 0 8px 22px rgba(0, 0, 0, 0.28);
}

:root[data-theme='dark'] .model-page .apple-segmented__thumb,
:root.dark .model-page .apple-segmented__thumb {
  background: rgba(59, 130, 246, 0.22);
  border-color: rgba(96, 165, 250, 0.36);
  box-shadow: 0 4px 12px rgba(0, 0, 0, 0.28);
}

:root[data-theme='dark'] .model-page .apple-flag-text--warn,
:root.dark .model-page .apple-flag-text--warn {
  color: #fbbf24;
}

:root[data-theme='dark'] .model-page .apple-primary-btn,
:root.dark .model-page .apple-primary-btn {
  color: #0b1533;
}

.el-dialog.model-dialog {
  border-radius: 22px;
  background: var(--el-bg-color-overlay, #ffffff);
  border: 1px solid var(--fg-glass-border, rgba(148, 197, 255, 0.52));
}

.el-dialog.model-dialog .el-dialog__header {
  margin-right: 0;
  padding: 18px 22px 14px;
  border-bottom: 1px solid var(--fg-card-border, rgba(148, 197, 255, 0.35));
}

.el-dialog.model-dialog .el-dialog__title {
  font-size: 16.5px;
  font-weight: 700;
  color: var(--fg-text-main, #0f172a);
}

.el-dialog.model-dialog .el-dialog__body {
  padding: 18px 22px 12px;
}

.el-dialog.model-dialog .el-dialog__footer {
  padding: 14px 22px 18px;
  border-top: 1px solid var(--fg-card-border, rgba(148, 197, 255, 0.35));
}

.el-dialog.model-dialog .dialog-cancel-btn {
  height: 36px;
  padding: 0 18px;
  border-radius: 999px;
  border: 1px solid var(--fg-card-border, rgba(15, 23, 42, 0.12));
  background: var(--fg-card-bg, #f8fafc);
  color: var(--fg-text-sub, #334155);
  font: inherit;
  font-size: 13px;
  font-weight: 600;
  cursor: pointer;
  margin-right: 8px;
}

.el-dialog.model-dialog .dialog-save-btn {
  height: 36px;
  padding: 0 20px;
  border: 0;
  border-radius: 999px;
  background: var(--fg-accent, #2563eb);
  color: #ffffff;
  font: inherit;
  font-size: 13px;
  font-weight: 600;
  cursor: pointer;
}

.el-dialog.model-dialog .dialog-save-btn:disabled {
  opacity: 0.55;
  cursor: not-allowed;
}

:root[data-theme='dark'] .el-dialog.model-dialog,
:root.dark .el-dialog.model-dialog {
  background: #0d162d;
  border-color: rgba(96, 165, 250, 0.24);
}

:root[data-theme='dark'] .el-dialog.model-dialog .dialog-save-btn,
:root.dark .el-dialog.model-dialog .dialog-save-btn {
  color: #0b1533;
}
</style>
