<script setup lang="ts">
import { computed, onMounted, ref, watch, type Component } from 'vue'
import { ElDialog, ElIcon, ElMessage, ElTooltip } from 'element-plus'
import {
  ArrowRight,
  Close,
  Collection,
  DataAnalysis,
  Document,
  Download,
  EditPen,
  Grid,
  Operation,
  Refresh,
  Search,
  Upload,
  WarningFilled,
} from '@element-plus/icons-vue'
import { agentSkillApi, validateSkillZip } from '@/api/agentSkills'
import { invalidateSkillsCache, preloadSkillsCache, type SkillApiItem } from '@/api/skillsMarket'

type CategoryTone = 'blue' | 'cyan' | 'amber' | 'emerald' | 'indigo'

interface CategoryVisualMeta {
  tone: CategoryTone
  icon: Component
}

const PAGE_SIZE = 24

const emit = defineEmits<{
  useSkill: [skill: SkillApiItem]
}>()

const skills = ref<SkillApiItem[]>([])
const loading = ref(false)
const uploading = ref(false)
const uploadDialogVisible = ref(false)
const selectedSkillFile = ref<File | null>(null)
const selectedSkillName = ref('')
const errorMessage = ref('')
const keyword = ref('')
const activeCategory = ref('全部')
const visibleCount = ref(PAGE_SIZE)

const searchInputRef = ref<HTMLInputElement | null>(null)
const skillFileInputRef = ref<HTMLInputElement | null>(null)
const searchCardRef = ref<HTMLDivElement | null>(null)
const searchFocused = ref(false)

const categories = computed(() => {
  const counts = new Map<string, number>()
  for (const skill of skills.value) {
    const category = skill.category?.trim() || '其他类'
    counts.set(category, (counts.get(category) || 0) + 1)
  }
  return [
    { name: '全部', count: skills.value.length },
    ...Array.from(counts, ([name, count]) => ({ name, count })),
  ]
})

const filteredSkills = computed(() => {
  const query = keyword.value.trim().toLocaleLowerCase()
  return skills.value.filter((skill) => {
    const category = skill.category?.trim() || '其他类'
    const matchesCategory = activeCategory.value === '全部' || category === activeCategory.value
    const matchesKeyword =
      !query ||
      [skill.name, skill.description, skill.category].some((value) =>
        value?.toLocaleLowerCase().includes(query),
      )
    return matchesCategory && matchesKeyword
  })
})

const visibleSkills = computed(() => filteredSkills.value.slice(0, visibleCount.value))
const hasActiveFilter = computed(
  () => keyword.value.trim().length > 0 || activeCategory.value !== '全部',
)

watch([keyword, activeCategory], () => {
  visibleCount.value = PAGE_SIZE
})

const resolveCategoryVisual = (category?: string): CategoryVisualMeta => {
  const text = (category || '').trim()
  if (/法规|条文|知识|制度|政策/.test(text)) {
    return { tone: 'blue', icon: Collection }
  }
  if (/警情|研判|线索|分析|侦查|预警/.test(text)) {
    return { tone: 'cyan', icon: DataAnalysis }
  }
  if (/材料|文件|文档|档案|提取|附件/.test(text)) {
    return { tone: 'amber', icon: Document }
  }
  if (/文书|汇报|校对|写作|笔录|报告/.test(text)) {
    return { tone: 'emerald', icon: EditPen }
  }
  return { tone: 'indigo', icon: Operation }
}

const clearSearch = () => {
  keyword.value = ''
  searchInputRef.value?.focus()
}

const handleSearchPointerMove = (event: MouseEvent) => {
  const el = searchCardRef.value
  if (!el) return
  const rect = el.getBoundingClientRect()
  el.style.setProperty('--mx', `${Math.round(event.clientX - rect.left)}px`)
  el.style.setProperty('--my', `${Math.round(event.clientY - rect.top)}px`)
  el.style.setProperty('--spotlight-opacity', '1')
}

const handleSearchPointerLeave = () => {
  searchCardRef.value?.style.setProperty('--spotlight-opacity', '0')
}

const loadSkills = async () => {
  loading.value = true
  errorMessage.value = ''
  try {
    invalidateSkillsCache()
    skills.value = await preloadSkillsCache()
    visibleCount.value = PAGE_SIZE
  } catch (error) {
    errorMessage.value = error instanceof Error ? error.message : '技能加载失败，请重试'
  } finally {
    loading.value = false
  }
}

const handleSkillFileChange = async (event: Event) => {
  const input = event.target as HTMLInputElement
  const file = input.files?.[0]
  input.value = ''
  if (!file) return
  try {
    const skillName = await validateSkillZip(file)
    if (skills.value.some((skill) => skill.name === skillName)) {
      throw new Error(`技能「${skillName}」已存在，请修改技能包名称`)
    }
    selectedSkillFile.value = file
    selectedSkillName.value = skillName
  } catch (error) {
    selectedSkillFile.value = null
    selectedSkillName.value = ''
    ElMessage.error(error instanceof Error ? error.message : '技能包校验失败')
  }
}

watch(uploadDialogVisible, (visible) => {
  if (!visible && !uploading.value) {
    selectedSkillFile.value = null
    selectedSkillName.value = ''
  }
})

const handleUploadSkill = async () => {
  if (!selectedSkillFile.value || uploading.value) return
  uploading.value = true
  try {
    const result = await agentSkillApi.upload(selectedSkillFile.value)
    ElMessage.success(result.message)
    uploadDialogVisible.value = false
    selectedSkillFile.value = null
    selectedSkillName.value = ''
    await loadSkills()
  } catch (error) {
    ElMessage.error(error instanceof Error ? error.message : '技能上传失败')
  } finally {
    uploading.value = false
  }
}

const handleGetTemplate = async () => {
  try {
    const template = await agentSkillApi.getTemplate()
    if (!template.download_url) {
      ElMessage.warning('模板接口未返回下载地址，请联系管理员确认')
      return
    }
    window.open(template.download_url, '_blank', 'noopener,noreferrer')
  } catch {
    ElMessage.error('获取技能模板失败')
  }
}

onMounted(() => {
  void loadSkills()
})
</script>

<template>
  <div class="skill-market-page" lang="zh-CN">
    <div class="market-container">
      <!-- 统一左对齐页头：标题与刷新按钮处于同一水平基线 -->
      <header class="market-header">
        <div class="market-header__copy">
          <h1 id="market-title" class="market-header__title">技能库</h1>
          <p class="market-header__subtitle">
            按业务场景查找智能技能，选中后即可带入问答输入框通过 @ 调用
          </p>
        </div>

        <div class="market-header__actions">
          <input
            ref="skillFileInputRef"
            class="sr-only"
            type="file"
            accept=".zip,application/zip"
            @change="handleSkillFileChange"
          />
          <button type="button" class="market-header-btn" @click="handleGetTemplate">
            <el-icon aria-hidden="true"><Download /></el-icon>
            <span>获取模板</span>
          </button>
          <button
            type="button"
            class="market-header-btn is-primary"
            :disabled="uploading"
            @click="uploadDialogVisible = true"
          >
            <el-icon aria-hidden="true"><Upload /></el-icon>
            <span>{{ uploading ? '上传中…' : '上传技能' }}</span>
          </button>
          <button
            type="button"
            class="market-refresh-btn symboolic-action tip-right tip-bottom"
            :class="{ 'is-spinning': loading }"
            :disabled="loading"
            aria-label="刷新技能列表"
            @click="loadSkills"
          >
            <el-icon aria-hidden="true"><Refresh /></el-icon>
            <span class="symboolic-tip">刷新技能列表</span>
          </button>
        </div>
      </header>

      <!-- 搜索框与分类筛选区（与下方卡片网格等宽对齐） -->
      <section class="market-toolbar" aria-label="检索与筛选">
        <div
          ref="searchCardRef"
          class="market-search-card"
          :class="{ 'is-focused': searchFocused }"
          @mousemove="handleSearchPointerMove"
          @mouseleave="handleSearchPointerLeave"
        >
          <div class="market-search-glow" aria-hidden="true"></div>
          <div class="market-search-rib" aria-hidden="true"></div>

          <div class="market-search-surface">
            <label class="sr-only" for="market-search-input">搜索技能</label>
            <el-icon class="market-search-icon" aria-hidden="true"><Search /></el-icon>
            <input
              id="market-search-input"
              ref="searchInputRef"
              v-model="keyword"
              type="text"
              class="market-search-input"
              placeholder="搜索技能名称、业务场景或功能描述..."
              @focus="searchFocused = true"
              @blur="searchFocused = false"
              @keydown.esc.stop="clearSearch"
            />
            <button
              v-if="keyword"
              type="button"
              class="market-search-clear symboolic-action"
              aria-label="清空搜索"
              @click="clearSearch"
            >
              <el-icon aria-hidden="true"><Close /></el-icon>
              <span class="symboolic-tip">清空搜索</span>
            </button>
          </div>
        </div>

        <div class="market-controls">
          <div class="market-category-list" role="tablist" aria-label="技能分类">
            <button
              v-for="category in categories"
              :key="category.name"
              type="button"
              role="tab"
              class="market-category-pill"
              :class="{ 'is-active': activeCategory === category.name }"
              :aria-selected="activeCategory === category.name"
              @click="activeCategory = category.name"
            >
              <span>{{ category.name }}</span>
              <span class="market-category-count">{{ category.count }}</span>
            </button>
          </div>

          <div class="market-controls-meta">
            <span v-if="!loading" class="market-result-count">
              <template v-if="hasActiveFilter">
                匹配 {{ filteredSkills.length }} / {{ skills.length }} 项
              </template>
              <template v-else> 共 {{ skills.length }} 项技能 </template>
            </span>
          </div>
        </div>
      </section>

      <!-- 技能列表主体 -->
      <section class="market-catalog" aria-labelledby="market-title">
        <div v-if="loading" class="market-grid" aria-busy="true" aria-label="正在加载技能">
          <div v-for="index in 6" :key="index" class="market-skeleton-card">
            <div class="market-skeleton-head">
              <span class="market-skeleton-icon"></span>
              <div class="market-skeleton-title-group">
                <span class="market-skeleton-line market-skeleton-line--title"></span>
                <span class="market-skeleton-line market-skeleton-line--cat"></span>
              </div>
            </div>
            <span class="market-skeleton-line"></span>
            <span class="market-skeleton-line market-skeleton-line--short"></span>
            <div class="market-skeleton-foot">
              <span class="market-skeleton-btn"></span>
            </div>
          </div>
        </div>

        <div v-else-if="errorMessage" class="market-state-card is-error" role="alert">
          <div class="market-state-icon is-error" aria-hidden="true">
            <el-icon><WarningFilled /></el-icon>
          </div>
          <h2>技能加载失败</h2>
          <p>{{ errorMessage }}</p>
          <button type="button" class="market-state-btn" @click="loadSkills">重新加载</button>
        </div>

        <div v-else-if="skills.length === 0" class="market-state-card">
          <div class="market-state-icon" aria-hidden="true">
            <el-icon><Grid /></el-icon>
          </div>
          <h2>暂无技能</h2>
          <p>技能服务暂未返回可用技能</p>
        </div>

        <div v-else-if="filteredSkills.length === 0" class="market-state-card">
          <div class="market-state-icon" aria-hidden="true">
            <el-icon><Search /></el-icon>
          </div>
          <h2>没有找到匹配的技能</h2>
          <p>试试更换关键词或切换其他业务分类</p>
        </div>

        <template v-else>
          <div class="market-grid">
            <article
              v-for="(skill, index) in visibleSkills"
              :key="skill.name"
              class="market-card"
              :style="{ '--card-index': Math.min(index, 11) }"
            >
              <div class="market-card__head">
                <span
                  class="market-card__icon"
                  :class="`is-${resolveCategoryVisual(skill.category).tone}`"
                  aria-hidden="true"
                >
                  <el-icon>
                    <component :is="resolveCategoryVisual(skill.category).icon" />
                  </el-icon>
                </span>

                <div class="market-card__head-meta">
                  <h3 class="market-card__title">{{ skill.name }}</h3>
                  <span class="market-card__cat">{{ skill.category || '其他类' }}</span>
                </div>
              </div>

              <el-tooltip
                :content="skill.description || '暂无技能描述'"
                placement="top-start"
                :show-after="250"
                popper-class="symboolic-el-tooltip market-desc-tooltip"
                transition="symboolic-tooltip"
              >
                <p class="market-card__desc">{{ skill.description || '暂无技能描述' }}</p>
              </el-tooltip>

              <div class="market-card__foot">
                <button type="button" class="market-card__cta" @click="emit('useSkill', skill)">
                  <span>在对话中使用</span>
                  <el-icon class="market-card__cta-arrow" aria-hidden="true">
                    <ArrowRight />
                  </el-icon>
                </button>
              </div>
            </article>
          </div>

          <div v-if="visibleCount < filteredSkills.length" class="market-more">
            <button type="button" class="market-more-btn" @click="visibleCount += PAGE_SIZE">
              加载更多技能（剩余 {{ filteredSkills.length - visibleSkills.length }} 项）
            </button>
          </div>
        </template>
      </section>
    </div>
    <el-dialog
      v-model="uploadDialogVisible"
      title="上传技能"
      width="440px"
      append-to-body
      :close-on-click-modal="!uploading"
      :close-on-press-escape="!uploading"
      :show-close="!uploading"
    >
      <p>请选择 ZIP 技能包。压缩包顶层只能有一个技能文件夹，文件夹中需包含：</p>
      <ul class="market-upload-requirements">
        <li><code>manifest.yaml</code>：技能配置文件</li>
        <li><code>prompt.md</code>：技能提示词</li>
        <li><code>handler.py</code>：技能处理逻辑</li>
      </ul>
      <el-button @click="skillFileInputRef?.click()">选择 ZIP 文件</el-button>
      <p v-if="selectedSkillFile" class="market-upload-selected">
        已选择：{{ selectedSkillFile.name }}（技能：{{ selectedSkillName }}）
      </p>
      <template #footer>
        <el-button :disabled="uploading" @click="uploadDialogVisible = false">取消</el-button>
        <el-button type="primary" :disabled="!selectedSkillFile" :loading="uploading" @click="handleUploadSkill">确认上传</el-button>
      </template>
    </el-dialog>
  </div>
</template>

<style scoped>
.skill-market-page {
  flex: 1;
  min-height: 0;
  height: 100%;
  overflow-y: auto;
  overflow-x: hidden;
  color: var(--fg-text-main);
  background: transparent;
  line-break: strict;
}

.market-container {
  width: min(100%, 1080px);
  margin: 0 auto;
  padding: 26px 32px 52px;
}

.sr-only {
  position: absolute;
  width: 1px;
  height: 1px;
  padding: 0;
  margin: -1px;
  overflow: hidden;
  clip: rect(0, 0, 0, 0);
  white-space: nowrap;
  border: 0;
}

.market-upload-requirements {
  padding-left: 22px;
  line-height: 1.9;
}

.market-upload-selected {
  overflow-wrap: anywhere;
  color: var(--fg-text-sub);
}

/* ==================== 统一左对齐页头 ==================== */
.market-header {
  display: flex;
  align-items: flex-end;
  justify-content: space-between;
  gap: 20px;
}

.market-header__copy {
  min-width: 0;
}

.market-header__title {
  margin: 0;
  font-size: 28px;
  font-weight: 800;
  letter-spacing: -0.02em;
  line-height: 1.25;
  color: var(--fg-text-main);
  text-wrap: balance;
}

:global(html[data-theme='dark'] .market-header__title) {
  color: #ffffff;
}

.market-header__subtitle {
  margin: 6px 0 0;
  font-size: 13.5px;
  line-height: 1.6;
  color: var(--fg-text-muted);
}

.market-header__actions {
  display: flex;
  align-items: center;
  gap: 10px;
  flex-shrink: 0;
}

.market-header-btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 6px;
  height: 34px;
  padding: 0 12px;
  border: 1px solid var(--fg-glass-border);
  border-radius: 9px;
  background: var(--fg-glass-bg);
  color: var(--fg-text-sub);
  font: inherit;
  font-size: 12px;
  font-weight: 600;
  white-space: nowrap;
  cursor: pointer;
}

.market-header-btn:hover:not(:disabled) {
  border-color: var(--fg-glass-border-strong);
  color: var(--fg-accent);
}

.market-header-btn.is-primary {
  border-color: var(--fg-accent);
  background: var(--fg-accent);
  color: #fff;
}

.market-header-btn.is-primary:hover:not(:disabled) {
  color: #fff;
  opacity: 0.9;
}

.market-header-btn:disabled {
  cursor: wait;
  opacity: 0.65;
}

.market-refresh-btn {
  width: 34px;
  height: 34px;
  border-radius: 999px;
  border: 1px solid var(--fg-glass-border);
  background: var(--fg-glass-bg);
  backdrop-filter: blur(16px);
  -webkit-backdrop-filter: blur(16px);
  color: var(--fg-text-sub);
  display: inline-flex;
  align-items: center;
  justify-content: center;
  cursor: pointer;
  transition:
    color 180ms ease,
    border-color 180ms ease,
    background-color 180ms ease;
}

.market-refresh-btn:hover:not(:disabled) {
  color: var(--fg-accent);
  border-color: var(--fg-glass-border-strong);
  background: var(--fg-card-hover);
}

.market-refresh-btn:disabled {
  opacity: 0.6;
  cursor: wait;
}

.market-refresh-btn.is-spinning :deep(.el-icon) {
  animation: marketSpin 0.85s linear infinite;
}

@keyframes marketSpin {
  from {
    transform: rotate(0deg);
  }
  to {
    transform: rotate(360deg);
  }
}

/* ==================== 搜索与分类栏 ==================== */
.market-toolbar {
  margin-top: 20px;
  display: flex;
  flex-direction: column;
  gap: 14px;
}

.market-search-card {
  --mx: -200px;
  --my: -200px;
  --spotlight-opacity: 0;
  position: relative;
  width: 100%;
  border-radius: 16px;
  isolation: isolate;
  box-shadow: 0 8px 24px rgba(15, 23, 42, 0.05);
  transition:
    transform 0.24s cubic-bezier(0.16, 1, 0.3, 1),
    box-shadow 0.28s ease;
}

.market-search-card:hover,
.market-search-card.is-focused {
  box-shadow:
    0 0 0 3px var(--fg-accent-soft),
    0 12px 28px rgba(30, 64, 175, 0.09);
}

:global(html[data-theme='dark'] .market-search-card) {
  box-shadow: 0 10px 28px rgba(0, 0, 0, 0.34);
}

:global(html[data-theme='dark'] .market-search-card:hover),
:global(html[data-theme='dark'] .market-search-card.is-focused) {
  box-shadow:
    0 0 0 3px var(--fg-accent-soft),
    0 14px 32px rgba(0, 0, 0, 0.48);
}

.market-search-glow {
  position: absolute;
  inset: 0;
  border-radius: inherit;
  pointer-events: none;
  z-index: 3;
  opacity: var(--spotlight-opacity);
  background: radial-gradient(
    240px circle at var(--mx) var(--my),
    rgba(99, 102, 241, 0.1) 0%,
    rgba(56, 189, 248, 0.05) 45%,
    transparent 74%
  );
  transition: opacity 0.24s ease;
}

.market-search-rib {
  position: absolute;
  top: 0;
  left: 20px;
  right: 20px;
  height: 1px;
  z-index: 4;
  pointer-events: none;
  background: linear-gradient(
    90deg,
    transparent 0%,
    rgba(255, 255, 255, 0.85) 35%,
    rgba(56, 189, 248, 0.7) 50%,
    rgba(255, 255, 255, 0.85) 65%,
    transparent 100%
  );
  opacity: 0.45;
  transition: opacity 0.24s ease;
}

.market-search-card:hover .market-search-rib,
.market-search-card.is-focused .market-search-rib {
  opacity: 0.9;
}

.market-search-surface {
  position: relative;
  z-index: 2;
  height: 48px;
  padding: 0 12px 0 16px;
  border-radius: inherit;
  background: var(--fg-glass-strong);
  border: 1px solid var(--fg-glass-border);
  backdrop-filter: blur(22px) saturate(160%);
  -webkit-backdrop-filter: blur(22px) saturate(160%);
  display: flex;
  align-items: center;
  gap: 10px;
  transition:
    border-color 0.2s ease,
    background-color 0.2s ease;
}

.market-search-card:hover .market-search-surface,
.market-search-card.is-focused .market-search-surface {
  border-color: var(--fg-accent);
}

.market-search-icon {
  font-size: 16px;
  color: var(--fg-text-muted);
  flex-shrink: 0;
  transition: color 180ms ease;
}

.market-search-card.is-focused .market-search-icon {
  color: var(--fg-accent);
}

.market-search-input {
  flex: 1;
  min-width: 0;
  height: 100%;
  border: 0;
  outline: none;
  background: transparent;
  color: var(--fg-text-main);
  font: inherit;
  font-size: 14px;
}

.market-search-input::placeholder {
  color: var(--fg-text-muted);
  opacity: 0.86;
}

.market-search-clear {
  width: 26px;
  height: 26px;
  border: 0;
  border-radius: 999px;
  background: rgba(148, 163, 184, 0.16);
  color: var(--fg-text-muted);
  display: inline-flex;
  align-items: center;
  justify-content: center;
  flex-shrink: 0;
  cursor: pointer;
  transition:
    color 160ms ease,
    background-color 160ms ease;
}

.market-search-clear:hover {
  color: var(--fg-text-main);
  background: rgba(148, 163, 184, 0.28);
}

.market-controls {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 16px;
}

.market-category-list {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 8px;
  min-width: 0;
}

.market-category-pill {
  height: 32px;
  padding: 0 13px;
  border-radius: 999px;
  border: 1px solid var(--fg-glass-border);
  background: var(--fg-glass-bg);
  backdrop-filter: blur(14px) saturate(140%);
  -webkit-backdrop-filter: blur(14px) saturate(140%);
  color: var(--fg-text-sub);
  font: inherit;
  font-size: 12.5px;
  font-weight: 600;
  display: inline-flex;
  align-items: center;
  gap: 6px;
  white-space: nowrap;
  cursor: pointer;
  transition:
    color 180ms ease,
    background-color 180ms ease,
    border-color 180ms ease,
    box-shadow 180ms ease;
}

.market-category-pill:hover {
  color: var(--fg-text-main);
  border-color: var(--fg-glass-border-strong);
  background: var(--fg-card-hover);
}

.market-category-pill.is-active {
  color: #ffffff;
  border-color: transparent;
  background: linear-gradient(135deg, #2563eb 0%, #1d4ed8 56%, #0284c7 100%);
  box-shadow: 0 6px 16px rgba(37, 99, 235, 0.26);
}

.market-category-count {
  padding: 1px 6px;
  border-radius: 999px;
  background: rgba(148, 163, 184, 0.16);
  color: var(--fg-text-muted);
  font-size: 11px;
  font-weight: 600;
  font-variant-numeric: tabular-nums;
  line-height: 1.4;
}

.market-category-pill.is-active .market-category-count {
  background: rgba(255, 255, 255, 0.22);
  color: #ffffff;
}

.market-controls-meta {
  display: flex;
  align-items: center;
  gap: 10px;
  flex-shrink: 0;
}

.market-result-count {
  color: var(--fg-text-muted);
  font-size: 12.5px;
  font-variant-numeric: tabular-nums;
  white-space: nowrap;
}

/* ==================== 技能网格与精简卡片 ==================== */
.market-catalog {
  margin-top: 20px;
}

.market-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(276px, 1fr));
  gap: 16px;
}

.market-card {
  position: relative;
  min-width: 0;
  padding: 18px 20px;
  border-radius: 18px;
  border: 1px solid var(--fg-glass-border);
  background: var(--fg-glass-bg);
  box-shadow: var(--fg-glass-shadow);
  backdrop-filter: blur(20px) saturate(145%);
  -webkit-backdrop-filter: blur(20px) saturate(145%);
  display: flex;
  flex-direction: column;
  animation: marketCardReveal 340ms cubic-bezier(0.22, 1, 0.36, 1) calc(var(--card-index, 0) * 28ms)
    both;
  transition:
    transform 200ms cubic-bezier(0.22, 1, 0.36, 1),
    border-color 200ms ease,
    background-color 200ms ease;
}

@keyframes marketCardReveal {
  from {
    opacity: 0;
    transform: translateY(10px);
  }
  to {
    opacity: 1;
    transform: translateY(0);
  }
}

.market-card:hover {
  border-color: var(--fg-glass-border-strong);
}

.market-card__head {
  display: flex;
  align-items: center;
  gap: 12px;
  min-width: 0;
}

.market-card__icon {
  width: 38px;
  height: 38px;
  border-radius: 11px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  font-size: 18px;
  flex-shrink: 0;
}

.market-card__icon.is-blue {
  background: rgba(37, 99, 235, 0.11);
  color: #2563eb;
  border: 1px solid rgba(37, 99, 235, 0.2);
}

.market-card__icon.is-cyan {
  background: rgba(6, 182, 212, 0.11);
  color: #0891b2;
  border: 1px solid rgba(6, 182, 212, 0.22);
}

.market-card__icon.is-amber {
  background: rgba(245, 158, 11, 0.11);
  color: #d97706;
  border: 1px solid rgba(245, 158, 11, 0.22);
}

.market-card__icon.is-emerald {
  background: rgba(16, 185, 129, 0.11);
  color: #059669;
  border: 1px solid rgba(16, 185, 129, 0.22);
}

.market-card__icon.is-indigo {
  background: rgba(99, 102, 241, 0.11);
  color: #4f46e5;
  border: 1px solid rgba(99, 102, 241, 0.22);
}

:global(html[data-theme='dark'] .market-card__icon.is-blue) {
  background: rgba(59, 130, 246, 0.18);
  color: #60a5fa;
  border-color: rgba(96, 165, 250, 0.28);
}

:global(html[data-theme='dark'] .market-card__icon.is-cyan) {
  color: #22d3ee;
}

:global(html[data-theme='dark'] .market-card__icon.is-amber) {
  color: #fbbf24;
}

:global(html[data-theme='dark'] .market-card__icon.is-emerald) {
  color: #34d399;
}

:global(html[data-theme='dark'] .market-card__icon.is-indigo) {
  color: #a5b4fc;
}

.market-card__head-meta {
  flex: 1;
  min-width: 0;
  display: flex;
  flex-direction: column;
  gap: 2px;
}

.market-card__title {
  margin: 0;
  overflow: hidden;
  color: var(--fg-text-main);
  font-size: 15.5px;
  font-weight: 700;
  line-height: 1.35;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.market-card__cat {
  font-size: 12px;
  color: var(--fg-text-muted);
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}

.market-card__desc {
  display: -webkit-box;
  margin: 12px 0 0;
  min-height: 44px;
  overflow: hidden;
  overflow-wrap: anywhere;
  color: var(--fg-text-sub);
  font-size: 13.5px;
  line-height: 1.63;
  -webkit-box-orient: vertical;
  -webkit-line-clamp: 2;
}

:global(.market-desc-tooltip.el-popper) {
  max-width: min(360px, calc(100vw - 32px));
  max-height: min(320px, calc(100vh - 32px));
  overflow-y: auto;
  overflow-wrap: anywhere;
  text-align: left;
  white-space: normal;
  line-height: 1.6;
}

.market-card__foot {
  display: flex;
  align-items: center;
  justify-content: flex-end;
  gap: 12px;
  margin-top: 14px;
  padding-top: 12px;
  border-top: 1px solid var(--fg-glass-border);
}

.market-card__cta {
  height: 30px;
  padding: 0 12px;
  border-radius: 999px;
  border: 1px solid rgba(37, 99, 235, 0.24);
  background: var(--fg-accent-soft);
  color: var(--fg-accent);
  font: inherit;
  font-size: 12px;
  font-weight: 600;
  display: inline-flex;
  align-items: center;
  gap: 4px;
  flex-shrink: 0;
  cursor: pointer;
  transition:
    color 180ms ease,
    border-color 180ms ease,
    background-color 180ms ease,
    box-shadow 180ms ease;
}

.market-card__cta-arrow {
  font-size: 12px;
  transition: transform 180ms cubic-bezier(0.22, 1, 0.36, 1);
}

.market-card__cta:hover {
  color: #ffffff;
  border-color: transparent;
  background: linear-gradient(135deg, #2563eb 0%, #1d4ed8 55%, #0284c7 100%);
  box-shadow: 0 6px 16px rgba(37, 99, 235, 0.28);
}

.market-card__cta:hover .market-card__cta-arrow {
  transform: translateX(2px);
}

/* ==================== 骨架屏与状态卡片 ==================== */
.market-skeleton-card {
  position: relative;
  overflow: hidden;
  padding: 18px 20px;
  border-radius: 18px;
  border: 1px solid var(--fg-glass-border);
  background: var(--fg-glass-bg);
  display: flex;
  flex-direction: column;
  gap: 10px;
}

.market-skeleton-card::after {
  content: '';
  position: absolute;
  inset: 0;
  background: linear-gradient(
    90deg,
    transparent,
    var(--app-skeleton-shimmer, rgba(255, 255, 255, 0.45)),
    transparent
  );
  animation: marketShimmer 1.4s infinite;
}

@keyframes marketShimmer {
  from {
    transform: translateX(-100%);
  }
  to {
    transform: translateX(100%);
  }
}

.market-skeleton-head,
.market-skeleton-foot {
  display: flex;
  align-items: center;
}

.market-skeleton-head {
  gap: 12px;
  margin-bottom: 2px;
}

.market-skeleton-title-group {
  flex: 1;
  display: flex;
  flex-direction: column;
  gap: 6px;
}

.market-skeleton-foot {
  justify-content: flex-end;
  margin-top: 6px;
  padding-top: 12px;
  border-top: 1px solid var(--fg-glass-border);
}

.market-skeleton-icon,
.market-skeleton-line,
.market-skeleton-btn {
  display: block;
  background: var(--app-skeleton-line-bg);
}

.market-skeleton-icon {
  width: 38px;
  height: 38px;
  border-radius: 11px;
  flex-shrink: 0;
}

.market-skeleton-line {
  width: 100%;
  height: 12px;
  border-radius: 6px;
}

.market-skeleton-line--title {
  width: 64%;
  height: 15px;
}

.market-skeleton-line--cat {
  width: 38%;
  height: 11px;
}

.market-skeleton-line--short {
  width: 72%;
}

.market-skeleton-btn {
  width: 88px;
  height: 30px;
  border-radius: 999px;
}

.market-state-card {
  padding: 48px 24px;
  border-radius: 20px;
  border: 1px solid var(--fg-glass-border);
  background: var(--fg-glass-bg);
  box-shadow: var(--fg-glass-shadow);
  backdrop-filter: blur(20px) saturate(145%);
  -webkit-backdrop-filter: blur(20px) saturate(145%);
  display: flex;
  flex-direction: column;
  align-items: center;
  text-align: center;
}

.market-state-icon {
  width: 48px;
  height: 48px;
  border-radius: 50%;
  background: var(--fg-accent-soft);
  color: var(--fg-accent);
  font-size: 22px;
  display: grid;
  place-items: center;
  margin-bottom: 14px;
}

.market-state-icon.is-error {
  background: var(--app-danger-soft);
  color: var(--app-danger);
}

.market-state-card h2 {
  margin: 0;
  font-size: 17px;
  font-weight: 700;
  color: var(--fg-text-main);
}

.market-state-card p {
  margin: 8px 0 0;
  color: var(--fg-text-muted);
  font-size: 13.5px;
}

.market-state-btn {
  margin-top: 18px;
  height: 36px;
  padding: 0 18px;
  border-radius: 999px;
  border: 1px solid rgba(37, 99, 235, 0.24);
  background: var(--fg-accent-soft);
  color: var(--fg-accent);
  font: inherit;
  font-size: 13px;
  font-weight: 600;
  cursor: pointer;
  transition:
    background-color 180ms ease,
    border-color 180ms ease;
}

.market-state-btn:hover {
  border-color: var(--fg-accent);
  background: var(--fg-card-hover);
}

.market-more {
  display: flex;
  justify-content: center;
  margin-top: 20px;
}

.market-more-btn {
  height: 36px;
  padding: 0 18px;
  border-radius: 999px;
  border: 1px solid var(--fg-glass-border);
  background: var(--fg-glass-bg);
  backdrop-filter: blur(16px);
  -webkit-backdrop-filter: blur(16px);
  color: var(--fg-text-sub);
  font: inherit;
  font-size: 13px;
  font-weight: 600;
  cursor: pointer;
  transition:
    color 180ms ease,
    border-color 180ms ease,
    background-color 180ms ease;
}

.market-more-btn:hover {
  color: var(--fg-accent);
  border-color: var(--fg-glass-border-strong);
  background: var(--fg-card-hover);
}

/* ==================== 焦点与响应式 ==================== */
.skill-market-page button:focus-visible {
  outline: 2px solid var(--fg-accent);
  outline-offset: 2px;
}

@media (max-width: 1024px) {
  .market-container {
    padding: 22px 22px 48px;
  }

  .market-grid {
    grid-template-columns: repeat(auto-fill, minmax(256px, 1fr));
  }
}

@media (max-width: 768px) {
  .market-container {
    padding: 14px 16px 40px;
  }

  /* 避让 ChatView 移动端左上角 36px 悬浮菜单按钮 */
  .market-header {
    padding-left: 46px;
    align-items: flex-start;
    flex-wrap: wrap;
    gap: 12px;
  }

  .market-header__actions {
    margin-left: auto;
  }

  .market-header__title {
    font-size: 24px;
  }

  .market-toolbar {
    margin-top: 16px;
    gap: 12px;
  }

  .market-controls {
    flex-direction: column;
    align-items: stretch;
    gap: 10px;
  }

  .market-category-list {
    flex-wrap: nowrap;
    overflow-x: auto;
    padding-bottom: 2px;
    scrollbar-width: none;
  }

  .market-category-list::-webkit-scrollbar {
    display: none;
  }

  .market-controls-meta {
    justify-content: space-between;
  }

  .market-catalog {
    margin-top: 16px;
  }

  .market-grid {
    grid-template-columns: 1fr;
    gap: 12px;
  }
}

@media (prefers-reduced-motion: reduce) {
  .market-card,
  .market-skeleton-card::after,
  .market-refresh-btn.is-spinning :deep(.el-icon) {
    animation: none;
  }

  .market-card,
  .market-search-card,
  .market-card__cta-arrow {
    transition: none;
  }
}
</style>
