<script setup lang="ts">
import { computed, onUnmounted, reactive, ref, watch } from 'vue'
import { useRouter } from 'vue-router'
import {
  ElButton,
  ElDialog,
  ElForm,
  ElFormItem,
  ElIcon,
  ElInput,
  ElMessage,
  ElSwitch,
} from 'element-plus'
import {
  Brush,
  Check,
  Close,
  Connection,
  Hide,
  Lock,
  Monitor,
  Moon,
  Sunny,
  View,
} from '@element-plus/icons-vue'
import { authApi } from '@/api/auth'
import { useTheme, type ThemeMode } from '@/composables/useTheme'
import { clearAuth, getStoredUserProfile, validatePasswordLength } from '@/utils/auth'
import {
  getDesktopPetConnectionStatus,
  isDesktopPetLinkEnabled,
  launchDesktopPet,
  onDesktopPetConnectionChange,
  setDesktopPetLinkEnabled,
  type DesktopPetConnectionStatus,
} from '@/utils/desktopPetBridge'

type SettingsMenuId = 'appearance' | 'companion' | 'security'

const visible = defineModel<boolean>('visible', { default: false })
const { themeMode, setThemeMode } = useTheme()
const router = useRouter()
const activeMenu = ref<SettingsMenuId>('appearance')
const savingPassword = ref(false)
const passwordVisible = ref(false)
const confirmPasswordVisible = ref(false)
const desktopPetEnabled = ref(isDesktopPetLinkEnabled())
const desktopPetStatus = ref<DesktopPetConnectionStatus>(getDesktopPetConnectionStatus())
const stopConnectionListener = onDesktopPetConnectionChange((status) => {
  desktopPetStatus.value = status
})
onUnmounted(stopConnectionListener)

const userProfile = computed(() => getStoredUserProfile())
const userLabel = computed(() => userProfile.value?.name || '当前用户')

const passwordForm = reactive({
  password: '',
  confirmPassword: '',
})

const hydratePasswordForm = () => {
  passwordForm.password = ''
  passwordForm.confirmPassword = ''
  passwordVisible.value = false
  confirmPasswordVisible.value = false
}

watch(
  visible,
  (nextVisible) => {
    if (nextVisible) {
      activeMenu.value = 'appearance'
      desktopPetEnabled.value = isDesktopPetLinkEnabled()
      hydratePasswordForm()
    }
  },
  { immediate: true },
)

const menuItems = computed(() => {
  const items: Array<{
    id: SettingsMenuId
    label: string
    description: string
    icon: typeof Brush
  }> = [
    {
      id: 'appearance',
      label: '外观主题',
      description: '界面明暗显示',
      icon: Brush,
    },
    {
      id: 'companion',
      label: '桌宠联动',
      description: '同步问答动作',
      icon: Connection,
    },
    {
      id: 'security',
      label: '账号安全',
      description: '修改登录密码',
      icon: Lock,
    },
  ]

  return items
})

const handleMenuClick = (id: SettingsMenuId) => {
  activeMenu.value = id
  if (id === 'companion' && desktopPetEnabled.value) setDesktopPetLinkEnabled(true)
}

const closeSettings = () => {
  visible.value = false
}

const handleDesktopPetToggle = (enabled: boolean) => {
  desktopPetEnabled.value = enabled
  setDesktopPetLinkEnabled(enabled)
  if (enabled && desktopPetStatus.value !== 'connected') launchDesktopPet()
}

const themeOptions: Array<{
  value: ThemeMode
  label: string
  description: string
  icon: typeof Sunny
  previewClass: string
}> = [
  {
    value: 'light',
    label: '浅色',
    description: '明亮清爽，适合白天办公',
    icon: Sunny,
    previewClass: 'theme-preview--light',
  },
  {
    value: 'dark',
    label: '深色',
    description: '降低亮度，适合夜间使用',
    icon: Moon,
    previewClass: 'theme-preview--dark',
  },
  {
    value: 'system',
    label: '跟随系统',
    description: '自动匹配操作系统设置',
    icon: Monitor,
    previewClass: 'theme-preview--system',
  },
]

const currentThemeLabel = computed(
  () => themeOptions.find((option) => option.value === themeMode.value)?.label ?? '跟随系统',
)

const passwordInputStyle = (visible: boolean) =>
  visible ? {} : { '-webkit-text-security': 'disc' }

const validatePasswordForm = () => {
  if (!passwordForm.password || !passwordForm.confirmPassword) {
    ElMessage.warning('请完整填写修改密码信息')
    return false
  }

  if (!validatePasswordLength(passwordForm.password)) {
    ElMessage.warning('密码长度不能少于6位')
    return false
  }

  if (passwordForm.password !== passwordForm.confirmPassword) {
    ElMessage.warning('两次输入的密码不一致')
    return false
  }

  return true
}

const handleChangePassword = async () => {
  if (!validatePasswordForm()) {
    return
  }

  savingPassword.value = true
  try {
    await authApi.changePassword({
      password: passwordForm.password,
    })
    ElMessage.success('密码修改成功，请使用新密码重新登录')
    visible.value = false
    clearAuth()
    await router.replace('/login')
  } catch (error) {
    ElMessage.error(error instanceof Error ? error.message : '修改密码失败')
  } finally {
    savingPassword.value = false
  }
}
</script>

<template>
  <el-dialog
    v-model="visible"
    width="820px"
    align-center
    destroy-on-close
    :show-close="false"
    class="system-settings-dialog"
  >
    <div class="settings-shell">
      <button class="settings-close" type="button" aria-label="关闭系统设置" @click="closeSettings">
        <el-icon><Close /></el-icon>
      </button>
      <aside class="settings-menu">
        <div class="settings-menu__header">
          <div class="settings-menu__title">系统设置</div>
          <div class="settings-menu__subtitle">个性化与账号安全</div>
        </div>

        <button
          v-for="item in menuItems"
          :key="item.id"
          class="settings-menu__item"
          :class="{ 'settings-menu__item--active': activeMenu === item.id }"
          type="button"
          @click="handleMenuClick(item.id)"
        >
          <span class="settings-menu__icon">
            <el-icon><component :is="item.icon" /></el-icon>
          </span>
          <span class="settings-menu__copy">
            <span class="settings-menu__label">{{ item.label }}</span>
            <span class="settings-menu__desc">{{ item.description }}</span>
          </span>
        </button>
      </aside>

      <section class="settings-content">
        <template v-if="activeMenu === 'appearance'">
          <div class="settings-content__header">
            <div>
              <h2>外观主题</h2>
              <p>当前模式：{{ currentThemeLabel }}</p>
            </div>
          </div>

          <div class="theme-grid">
            <button
              v-for="option in themeOptions"
              :key="option.value"
              class="theme-card"
              :class="{ 'theme-card--active': themeMode === option.value }"
              type="button"
              @click="setThemeMode(option.value, $event)"
            >
              <span class="theme-card__check">
                <el-icon><Check /></el-icon>
              </span>
              <span class="theme-card__preview" :class="option.previewClass">
                <span class="theme-preview__sidebar"></span>
                <span class="theme-preview__main">
                  <span></span>
                  <span></span>
                  <span></span>
                </span>
              </span>
              <span class="theme-card__body">
                <span class="theme-card__icon">
                  <el-icon><component :is="option.icon" /></el-icon>
                </span>
                <span>
                  <span class="theme-card__title">{{ option.label }}</span>
                  <span class="theme-card__desc">{{ option.description }}</span>
                </span>
              </span>
            </button>
          </div>
        </template>

        <template v-else-if="activeMenu === 'companion'">
          <div class="settings-content__header">
            <div>
              <h2>桌宠联动</h2>
              <p>控制 Web 问答与桌面萌宠之间的动作同步</p>
            </div>
          </div>

          <div class="companion-panel">
            <div class="companion-panel__copy">
              <span class="companion-panel__icon">
                <el-icon><Connection /></el-icon>
              </span>
              <span>
                <span class="companion-panel__title">启用问答联动</span>
                <span class="companion-panel__desc">
                  开启后，桌宠会根据问候、研判和回答完成状态自动切换动作。
                </span>
              </span>
            </div>
            <el-switch
              :model-value="desktopPetEnabled"
              aria-label="启用桌宠问答联动"
              @update:model-value="handleDesktopPetToggle"
            />
          </div>

          <div v-if="desktopPetEnabled" class="companion-setup" aria-live="polite">
            <p v-if="desktopPetStatus === 'connected'" class="companion-setup__status">
              桌宠已连接，问答动作正在同步。
            </p>
            <template v-else>
              <p class="companion-setup__status">
                {{ desktopPetStatus === 'connecting' ? '正在检测桌宠…' : '尚未连接到桌宠。请确认程序已启动，并允许浏览器访问此设备。' }}
              </p>
              <div class="companion-setup__actions">
                <el-button @click="launchDesktopPet">启动已安装桌宠</el-button>
                <el-button type="primary" tag="a" href="/desktop-pet/setup.exe" download>
                  下载桌宠安装包
                </el-button>
              </div>
            </template>
          </div>

          <p class="companion-note">
            关闭后将停止连接桌宠通信服务，桌宠恢复默认对讲机动作；桌宠程序本身不会退出。
          </p>
        </template>

        <template v-else-if="activeMenu === 'security'">
          <div class="settings-content__header">
            <div>
              <h2>账号安全</h2>
              <p>{{ userLabel }}，修改后需要重新登录</p>
            </div>
          </div>

          <div class="security-panel">
            <div class="security-panel__summary">
              <span class="security-panel__icon">
                <el-icon><Lock /></el-icon>
              </span>
              <span>
                <span class="security-panel__title">修改登录密码</span>
                <span class="security-panel__desc">设置不少于 6 位的新密码。</span>
              </span>
            </div>

            <el-form
              class="password-form"
              label-position="top"
              :model="passwordForm"
              @submit.prevent
            >
              <el-form-item label="新密码" required>
                <el-input
                  v-model="passwordForm.password"
                  type="text"
                  name="settings_new_password"
                  autocomplete="new-password"
                  :input-style="passwordInputStyle(passwordVisible)"
                  placeholder="请输入新密码"
                >
                  <template #suffix>
                    <el-icon
                      class="password-toggle"
                      @mousedown.prevent
                      @click="passwordVisible = !passwordVisible"
                    >
                      <component :is="passwordVisible ? Hide : View" />
                    </el-icon>
                  </template>
                </el-input>
              </el-form-item>
              <el-form-item label="确认新密码" required>
                <el-input
                  v-model="passwordForm.confirmPassword"
                  type="text"
                  name="settings_confirm_password"
                  autocomplete="new-password"
                  :input-style="passwordInputStyle(confirmPasswordVisible)"
                  placeholder="请再次输入新密码"
                >
                  <template #suffix>
                    <el-icon
                      class="password-toggle"
                      @mousedown.prevent
                      @click="confirmPasswordVisible = !confirmPasswordVisible"
                    >
                      <component :is="confirmPasswordVisible ? Hide : View" />
                    </el-icon>
                  </template>
                </el-input>
              </el-form-item>

              <div class="settings-actions">
                <el-button @click="hydratePasswordForm">重置</el-button>
                <el-button type="primary" :loading="savingPassword" @click="handleChangePassword">
                  保存新密码
                </el-button>
              </div>
            </el-form>
          </div>
        </template>
      </section>
    </div>
  </el-dialog>
</template>

<style scoped>
:global(.system-settings-dialog.el-dialog) {
  --el-dialog-bg-color: var(--app-panel);
  padding: 0;
  overflow: hidden;
  border: 1px solid var(--app-border);
  border-radius: 18px;
  background: var(--app-panel);
  background-color: var(--app-panel);
  box-shadow:
    0 30px 80px rgba(15, 23, 42, 0.22),
    0 8px 24px rgba(15, 23, 42, 0.1);
}

:global(.system-settings-dialog .el-dialog__header) {
  display: none;
}

:global(.system-settings-dialog .el-dialog__body) {
  padding: 0;
  background: var(--app-panel);
  background-color: var(--app-panel);
}

.settings-shell {
  position: relative;
  display: grid;
  grid-template-columns: 230px minmax(0, 1fr);
  min-height: 510px;
  color: var(--app-text);
  background: var(--app-panel);
  background-color: var(--app-panel);
}

.settings-close {
  position: absolute;
  top: 14px;
  right: 14px;
  z-index: 2;
  width: 32px;
  height: 32px;
  display: grid;
  place-items: center;
  border: 1px solid transparent;
  border-radius: 10px;
  color: var(--app-text-muted);
  background: transparent;
  cursor: pointer;
  transition:
    background 0.2s ease,
    border-color 0.2s ease,
    color 0.2s ease;
}

.settings-close:hover {
  color: var(--app-text);
  border-color: var(--app-border);
  background: var(--app-panel-muted);
}

.settings-close .el-icon {
  font-size: 17px;
}

.settings-menu {
  padding: 22px 14px;
  border-right: 1px solid var(--app-border);
  background: var(--app-panel-muted);
  background-color: var(--app-panel-muted);
}

.settings-menu__header {
  padding: 0 10px 18px;
}

.settings-menu__title {
  font-size: 18px;
  font-weight: 760;
  line-height: 1.2;
}

.settings-menu__subtitle {
  margin-top: 5px;
  color: var(--app-text-muted);
  font-size: 12px;
}

.settings-menu__item {
  width: 100%;
  min-height: 58px;
  display: flex;
  align-items: center;
  gap: 12px;
  padding: 10px;
  border: 1px solid transparent;
  border-radius: 14px;
  color: var(--app-text-muted);
  background: transparent;
  cursor: pointer;
  text-align: left;
  transition:
    background 0.2s ease,
    border-color 0.2s ease,
    color 0.2s ease;
}

.settings-menu__item:hover,
.settings-menu__item--active {
  color: var(--app-text);
  border-color: var(--app-primary-soft);
  background: var(--app-primary-soft);
}

.settings-menu__icon {
  width: 36px;
  height: 36px;
  flex: 0 0 36px;
  display: grid;
  place-items: center;
  border-radius: 12px;
  color: var(--app-primary);
  background: var(--app-panel);
  box-shadow: 0 8px 18px rgba(15, 23, 42, 0.06);
}

.settings-menu__copy,
.settings-menu__label,
.settings-menu__desc {
  display: block;
  min-width: 0;
}

.settings-menu__label {
  color: var(--app-text);
  font-size: 14px;
  font-weight: 700;
}

.settings-menu__desc {
  margin-top: 2px;
  color: var(--app-text-muted);
  font-size: 12px;
}

.settings-content {
  min-width: 0;
  padding: 26px 28px 30px;
}

.settings-content__header {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  margin-bottom: 22px;
}

.settings-content__header h2 {
  margin: 0;
  color: var(--app-text);
  font-size: 22px;
  font-weight: 780;
  letter-spacing: 0;
}

.settings-content__header p {
  margin: 7px 0 0;
  color: var(--app-text-muted);
  font-size: 13px;
}

.theme-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 14px;
}

.theme-card {
  position: relative;
  min-width: 0;
  padding: 12px;
  border: 1px solid var(--app-border);
  border-radius: 16px;
  color: var(--app-text);
  background: var(--app-panel);
  background-color: var(--app-panel);
  cursor: pointer;
  text-align: left;
  transition:
    transform 0.2s ease,
    border-color 0.2s ease,
    box-shadow 0.2s ease;
}

.theme-card:hover,
.theme-card--active {
  border-color: var(--app-primary);
  box-shadow: 0 16px 32px rgba(37, 99, 235, 0.14);
}

.theme-card:hover {
  transform: translateY(-2px);
}

.theme-card--active .theme-card__check {
  opacity: 1;
  transform: scale(1);
}

.theme-card__check {
  position: absolute;
  top: 10px;
  right: 10px;
  z-index: 2;
  width: 24px;
  height: 24px;
  display: grid;
  place-items: center;
  border-radius: 50%;
  color: #ffffff;
  background: var(--app-primary);
  opacity: 0;
  transform: scale(0.82);
  transition:
    opacity 0.2s ease,
    transform 0.2s ease;
}

.theme-card__preview {
  height: 104px;
  display: grid;
  grid-template-columns: 34px 1fr;
  gap: 9px;
  padding: 10px;
  overflow: hidden;
  border-radius: 12px;
}

.theme-preview--light {
  background: #eef4ff;
}

.theme-preview--dark {
  background: #0f172a;
}

.theme-preview--system {
  background: linear-gradient(135deg, #eef4ff 0 50%, #0f172a 50% 100%);
}

.theme-preview__sidebar {
  border-radius: 8px;
  background: rgba(79, 124, 255, 0.65);
}

.theme-preview__main {
  display: flex;
  flex-direction: column;
  gap: 8px;
  padding: 9px;
  border-radius: 10px;
  background: rgba(255, 255, 255, 0.82);
}

.theme-preview--dark .theme-preview__main,
.theme-preview--system .theme-preview__main {
  background: rgba(15, 23, 42, 0.72);
}

.theme-preview__main span {
  height: 9px;
  border-radius: 99px;
  background: rgba(79, 124, 255, 0.34);
}

.theme-preview__main span:nth-child(1) {
  width: 68%;
}

.theme-preview__main span:nth-child(2) {
  width: 92%;
}

.theme-preview__main span:nth-child(3) {
  width: 54%;
}

.theme-card__body {
  display: flex;
  align-items: flex-start;
  gap: 10px;
  margin-top: 12px;
}

.theme-card__icon {
  width: 32px;
  height: 32px;
  flex: 0 0 32px;
  display: grid;
  place-items: center;
  border-radius: 10px;
  color: var(--app-primary);
  background: var(--app-primary-soft);
}

.theme-card__title,
.theme-card__desc {
  display: block;
}

.theme-card__title {
  font-size: 14px;
  font-weight: 760;
}

.theme-card__desc {
  margin-top: 3px;
  color: var(--app-text-muted);
  font-size: 12px;
  line-height: 1.45;
}

.security-panel {
  padding: 18px;
  border: 1px solid var(--app-border);
  border-radius: 16px;
  background: var(--app-panel-muted);
}

.companion-panel {
  min-height: 92px;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 20px;
  padding: 18px;
  border: 1px solid var(--app-border);
  border-radius: 16px;
  background: var(--app-panel-muted);
}

.companion-panel__copy {
  min-width: 0;
  display: flex;
  align-items: center;
  gap: 12px;
}

.companion-panel__icon {
  width: 42px;
  height: 42px;
  flex: 0 0 42px;
  display: grid;
  place-items: center;
  border-radius: 14px;
  color: var(--app-primary);
  background: var(--app-primary-soft);
}

.companion-panel__title,
.companion-panel__desc {
  display: block;
}

.companion-panel__title {
  color: var(--app-text);
  font-size: 15px;
  font-weight: 760;
}

.companion-panel__desc,
.companion-note {
  color: var(--app-text-muted);
  font-size: 12px;
  line-height: 1.6;
}

.companion-panel__desc {
  margin-top: 3px;
}

.companion-note {
  margin: 12px 2px 0;
}

.companion-setup {
  margin-top: 12px;
  padding: 14px 16px;
  border: 1px solid var(--app-border);
  border-radius: 12px;
  background: var(--app-panel-muted);
}

.companion-setup__status {
  margin: 0;
  color: var(--app-text-muted);
  font-size: 13px;
  line-height: 1.6;
}

.companion-setup__actions {
  display: flex;
  flex-wrap: wrap;
  gap: 10px;
  margin-top: 12px;
}

.security-panel__summary {
  display: flex;
  align-items: center;
  gap: 12px;
  margin-bottom: 20px;
}

.security-panel__icon {
  width: 42px;
  height: 42px;
  flex: 0 0 42px;
  display: grid;
  place-items: center;
  border-radius: 14px;
  color: #ffffff;
  background: linear-gradient(135deg, var(--app-primary), #7dd3fc);
  box-shadow: 0 10px 24px rgba(37, 99, 235, 0.22);
}

.security-panel__title,
.security-panel__desc {
  display: block;
}

.security-panel__title {
  color: var(--app-text);
  font-size: 15px;
  font-weight: 760;
}

.security-panel__desc {
  margin-top: 3px;
  color: var(--app-text-muted);
  font-size: 12px;
}

.password-form {
  display: grid;
  gap: 2px;
}

.password-form :deep(.el-form-item__label) {
  color: var(--app-text);
  font-weight: 650;
}

.password-form :deep(.el-input__wrapper) {
  min-height: 42px;
  border-radius: 12px;
  background-color: var(--app-panel);
}

.password-toggle {
  cursor: pointer;
  color: var(--app-text-muted);
}

.password-toggle:hover {
  color: var(--app-primary);
}

.settings-actions {
  display: flex;
  justify-content: flex-end;
  gap: 10px;
  margin-top: 8px;
}

.settings-actions :deep(.el-button) {
  min-width: 92px;
  border-radius: 12px;
  font-weight: 650;
}

@media (max-width: 780px) {
  :global(.system-settings-dialog.el-dialog) {
    width: min(94vw, 820px) !important;
  }

  .settings-shell {
    grid-template-columns: 1fr;
  }

  .settings-menu {
    border-right: 0;
    border-bottom: 1px solid var(--app-border);
  }

  .theme-grid {
    grid-template-columns: 1fr;
  }
}
</style>
