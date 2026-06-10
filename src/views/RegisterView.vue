<template>
  <div class="auth-page">
    <main class="auth-card">
      <header class="auth-header">
        <h1>{{ isChangePassword ? '修改密码' : '注册账号' }}</h1>
        <p>{{ isChangePassword ? '请填写账号信息并设置新密码' : '请填写用户信息完成注册' }}</p>
      </header>

      <el-form label-position="top" :model="form" autocomplete="off" @submit.prevent>
        <el-form-item label="姓名" :required="!isChangePassword">
          <el-input
            v-model.trim="form.name"
            v-bind="noAutofillAttrs('register_full_name')"
            placeholder="请输入姓名"
          />
        </el-form-item>
        <el-form-item label="身份证号" required>
          <el-input
            v-model.trim="form.idCard"
            v-bind="noAutofillAttrs(inputName('identity_no'))"
            placeholder="请输入身份证号"
          />
        </el-form-item>
        <el-form-item label="手机号" :required="!isChangePassword">
          <el-input
            v-model.trim="form.phone"
            v-bind="noAutofillAttrs('register_mobile_no')"
            placeholder="请输入手机号"
          />
        </el-form-item>
        <el-form-item label="单位" :required="!isChangePassword">
          <el-input
            v-model.trim="form.company"
            v-bind="noAutofillAttrs('register_org_name')"
            placeholder="请输入单位，如：南通市公安局"
          />
        </el-form-item>
        <el-form-item label="部门" :required="!isChangePassword">
          <el-input
            v-model.trim="form.department"
            v-bind="noAutofillAttrs('register_org_unit')"
            placeholder="请输入部门，如：情报指挥中心"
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
      </el-form>

      <div class="auth-actions">
        <el-button @click="router.push('/login')">返回登录</el-button>
        <el-button type="primary" :loading="loading" @click="handleSubmit">
          {{ isChangePassword ? '保存新密码' : '注册' }}
        </el-button>
      </div>
    </main>
  </div>
</template>

<script setup lang="ts">
import { computed, reactive, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { ElMessage } from 'element-plus'
import { Hide, View } from '@element-plus/icons-vue'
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

<style scoped>
.auth-page {
  min-height: 100vh;
  display: flex;
  align-items: center;
  justify-content: center;
  padding: 32px;
  background:
    radial-gradient(circle at 20% 20%, var(--app-primary-softer), transparent 36%), var(--app-bg);
}

.auth-card {
  width: min(520px, 100%);
  padding: 32px;
  border: 1px solid var(--app-border-hover);
  border-radius: 20px;
  background: var(--app-panel-elevated);
  box-shadow: var(--app-shadow);
  backdrop-filter: blur(18px);
}

.auth-header {
  margin-bottom: 24px;
}

.auth-header h1 {
  margin: 0 0 8px;
  color: var(--app-text);
  font-size: 26px;
}

.auth-header p {
  margin: 0;
  color: var(--app-text-muted);
}

.auth-actions {
  display: flex;
  justify-content: flex-end;
  gap: 12px;
  margin-top: 8px;
}

:deep(.el-form-item__label) {
  color: var(--app-text);
}

.password-toggle {
  cursor: pointer;
  color: var(--app-text-muted);
}

.password-toggle:hover {
  color: var(--app-text);
}
</style>
