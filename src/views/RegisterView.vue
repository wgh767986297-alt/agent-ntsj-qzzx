<template>
  <div class="auth-page">
    <LoginWaveBackground />

    <main class="auth-card">
      <header class="auth-header">
        <h1>{{ isChangePassword ? '修改密码' : '注册账号' }}</h1>
        <p v-if="isChangePassword">填写账号信息并设置新密码</p>
      </header>

      <el-form
        class="auth-form"
        label-position="top"
        :model="form"
        autocomplete="off"
        @submit.prevent="handleSubmit"
      >
        <div class="register-grid">
          <el-form-item label="姓名" :required="!isChangePassword">
            <el-input
              v-model.trim="form.name"
              v-bind="noAutofillAttrs('register_full_name')"
              placeholder="请输入姓名"
            />
          </el-form-item>

          <el-form-item label="手机号" :required="!isChangePassword">
            <el-input
              v-model.trim="form.phone"
              v-bind="noAutofillAttrs('register_mobile_no')"
              placeholder="请输入手机号"
            />
          </el-form-item>

          <el-form-item class="is-full" label="身份证号" required>
            <el-input
              v-model.trim="form.idCard"
              v-bind="noAutofillAttrs(inputName('identity_no'))"
              placeholder="请输入身份证号"
            />
          </el-form-item>

          <el-form-item label="单位" :required="!isChangePassword">
            <el-input
              v-model.trim="form.company"
              v-bind="noAutofillAttrs('register_org_name')"
              placeholder="如：南通市公安局"
            />
          </el-form-item>

          <el-form-item label="部门" :required="!isChangePassword">
            <el-input
              v-model.trim="form.department"
              v-bind="noAutofillAttrs('register_org_unit')"
              placeholder="如：情报指挥中心"
            />
          </el-form-item>

          <el-form-item :label="isChangePassword ? '新密码' : '密码'" required>
            <el-input
              v-model="form.password"
              type="text"
              v-bind="noAutofillAttrs(inputName('secret_value'))"
              :input-style="passwordInputStyle(passwordVisible)"
              :placeholder="isChangePassword ? '请输入新密码' : '请输入密码'"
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

          <el-form-item :label="isChangePassword ? '确认新密码' : '确认密码'" required>
            <el-input
              v-model="confirmPassword"
              type="text"
              v-bind="noAutofillAttrs(inputName('secret_confirm_value'))"
              :input-style="passwordInputStyle(confirmPasswordVisible)"
              :placeholder="isChangePassword ? '请再次输入新密码' : '请再次输入密码'"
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
        </div>

        <button type="submit" class="submit-btn" :disabled="loading">
          <span>{{ loading ? '提交中...' : isChangePassword ? '保存新密码' : '立即注册' }}</span>
        </button>
      </el-form>

      <p class="back-login-link">
        已有账号？
        <a href="#" @click.prevent="router.push('/login')">返回登录</a>
      </p>
    </main>
  </div>
</template>

<script setup lang="ts">
import { computed, reactive, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { ElMessage } from 'element-plus'
import { Hide, View } from '@element-plus/icons-vue'
import LoginWaveBackground from '@/components/login/LoginWaveBackground.vue'
import { authApi } from '@/api/auth'
import { validateIdCard, validatePasswordLength } from '@/utils/auth'

const router = useRouter()
const route = useRoute()
const loading = ref(false)
const confirmPassword = ref('')
const passwordVisible = ref(false)
const confirmPasswordVisible = ref(false)

const form = reactive({
  name: '',
  idCard: '',
  phone: '',
  company: '',
  department: '',
  password: '',
})

const isChangePassword = computed(() => route.name === 'ChangePassword')
const inputName = (name: string) => `${isChangePassword.value ? 'change' : 'register'}_${name}`

const noAutofillAttrs = (name: string) => ({
  name,
  autocomplete: 'new-password',
  'data-lpignore': 'true',
  'data-1p-ignore': 'true',
  'data-form-type': 'other',
})

const passwordInputStyle = (visible: boolean) =>
  visible ? {} : { '-webkit-text-security': 'disc' }

const validate = () => {
  const requiredValues = isChangePassword.value
    ? [form.idCard, form.password, confirmPassword.value]
    : [...Object.values(form), confirmPassword.value]

  if (requiredValues.some((value) => !value)) {
    ElMessage.warning(isChangePassword.value ? '请完整填写修改密码信息' : '请完整填写注册信息')
    return false
  }

  // 校验身份证号码
  if (!validateIdCard(form.idCard)) {
    ElMessage.warning('请输入有效的身份证号码')
    return false
  }

  // 校验密码长度不少于6位
  if (!validatePasswordLength(form.password)) {
    ElMessage.warning('密码长度不能少于6位')
    return false
  }

  if (form.password !== confirmPassword.value) {
    ElMessage.warning('两次输入的密码不一致')
    return false
  }

  return true
}

const handleSubmit = async () => {
  if (!validate()) {
    return
  }

  loading.value = true
  try {
    if (isChangePassword.value) {
      await authApi.changePassword({
        password: form.password,
      })
      ElMessage.success('密码修改成功，请重新登录')
    } else {
      await authApi.register({ ...form })
      ElMessage.success('注册成功，请登录')
    }

    await router.replace('/login')
  } catch (error) {
    ElMessage.error(
      error instanceof Error ? error.message : isChangePassword.value ? '修改密码失败' : '注册失败',
    )
  } finally {
    loading.value = false
  }
}
</script>

<style lang="scss" scoped>
.auth-page {
  position: relative;
  isolation: isolate;
  display: flex;
  height: 100vh;
  height: 100dvh;
  padding: clamp(24px, 4vw, 48px) 20px;
  overflow-x: hidden;
  overflow-y: auto;
  background: #f4f7fc;
  color-scheme: light;
}

.auth-card {
  position: relative;
  z-index: 1;
  width: min(560px, 100%);
  margin: auto;
  padding: clamp(28px, 3.6vw, 44px);
  border: 1px solid rgba(255, 255, 255, 0.62);
  border-radius: 26px;
  background: rgba(244, 248, 255, 0.78);
  color: #0f172a;
  box-shadow:
    0 24px 56px -18px rgba(15, 23, 42, 0.14),
    inset 0 1px 0 rgba(255, 255, 255, 0.75);
  animation: auth-arrive 520ms cubic-bezier(0.16, 1, 0.3, 1) both;
}

@supports ((backdrop-filter: blur(1px)) or (-webkit-backdrop-filter: blur(1px))) {
  .auth-card {
    background: rgba(255, 255, 255, 0.04);
    -webkit-backdrop-filter: blur(22px) saturate(135%);
    backdrop-filter: blur(22px) saturate(135%);
  }
}

.auth-header {
  margin-bottom: 24px;
  text-align: left;

  h1 {
    margin: 0;
    color: #0f172a;
    font-size: 32px;
    font-weight: 800;
    letter-spacing: -0.02em;
    line-height: 1.2;
  }

  p {
    margin: 6px 0 0;
    color: #475569;
    font-size: 14px;
  }
}

.register-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 16px 18px;
  margin-bottom: 24px;
}

.is-full {
  grid-column: 1 / -1;
}

.auth-page .auth-card .auth-form :deep(.el-form-item) {
  margin-bottom: 0;
}

.auth-page .auth-card .auth-form :deep(.el-form-item__label) {
  display: inline-flex;
  align-items: center;
  height: auto;
  margin-bottom: 6px;
  padding: 0;
  color: #0f172a;
  font-size: 13px;
  font-weight: 600;
  line-height: 1.4;
}

.auth-page .auth-card .auth-form :deep(.el-input) {
  width: 100%;
}

.auth-page .auth-card .auth-form :deep(.el-input__wrapper) {
  width: 100%;
  height: 46px;
  padding: 0 14px;
  border-radius: 12px;
  background: rgba(255, 255, 255, 0.52);
  box-shadow: 0 0 0 1px rgba(255, 255, 255, 0.65) inset;
  transition:
    box-shadow 0.2s ease,
    background-color 0.2s ease;
}

.auth-page .auth-card .auth-form :deep(.el-input__wrapper:hover) {
  box-shadow: 0 0 0 1px rgba(37, 99, 235, 0.45) inset;
}

.auth-page .auth-card .auth-form :deep(.el-input__wrapper.is-focus) {
  background: rgba(255, 255, 255, 0.88);
  box-shadow:
    0 0 0 1px #2563eb inset,
    0 0 0 3px rgba(37, 99, 235, 0.14);
}

.auth-page .auth-card .auth-form :deep(.el-input__inner) {
  color: #0f172a;
  font-size: 14px;
}

.auth-page .auth-card .auth-form :deep(.el-input__inner::placeholder) {
  color: #64748b;
  opacity: 0.78;
}

.password-toggle {
  cursor: pointer;
  color: #64748b;
  font-size: 16px;
  transition: color 0.2s ease;

  &:hover {
    color: #2563eb;
  }
}

.submit-btn {
  display: flex;
  width: 100%;
  height: 48px;
  align-items: center;
  justify-content: center;
  padding: 0 1rem;
  border: 1px solid rgba(255, 255, 255, 0.14);
  border-radius: 12px;
  background: linear-gradient(135deg, #2563eb 0%, #1d4ed8 100%);
  color: #ffffff;
  cursor: pointer;
  font: inherit;
  font-size: 0.95rem;
  font-weight: 650;
  letter-spacing: 0.14em;
  box-shadow:
    0 12px 26px -10px rgba(37, 99, 235, 0.55),
    inset 0 1px 0 rgba(255, 255, 255, 0.22);
  transition:
    box-shadow 0.2s ease,
    transform 0.18s cubic-bezier(0.16, 1, 0.3, 1),
    filter 0.2s ease;

  &:hover:not(:disabled) {
    box-shadow:
      0 16px 32px -8px rgba(37, 99, 235, 0.65),
      inset 0 1px 0 rgba(255, 255, 255, 0.28);
    transform: translateY(-1px);
    filter: brightness(1.06);
  }

  &:active:not(:disabled) {
    transform: scale(0.99);
  }

  &:disabled {
    cursor: not-allowed;
    opacity: 0.7;
  }

  &:focus-visible {
    outline: 2px solid #2563eb;
    outline-offset: 2px;
  }
}

.back-login-link {
  margin: 22px 0 0;
  color: #64748b;
  font-size: 14px;
  text-align: center;

  a {
    color: #2563eb;
    font-weight: 600;
    text-decoration: none;

    &:hover {
      text-decoration: underline;
    }
  }
}

@keyframes auth-arrive {
  from {
    opacity: 0;
    transform: translateY(12px);
  }
  to {
    opacity: 1;
    transform: translateY(0);
  }
}

@media (max-width: 600px) {
  .auth-card {
    padding: 26px 20px;
    border-radius: 22px;
  }

  .register-grid {
    grid-template-columns: minmax(0, 1fr);
    gap: 14px;
  }
}

@media (prefers-reduced-motion: reduce) {
  .auth-card {
    animation: ui-fade-in 220ms ease-out both;
  }

  .submit-btn {
    transition: none;
  }
}
</style>
