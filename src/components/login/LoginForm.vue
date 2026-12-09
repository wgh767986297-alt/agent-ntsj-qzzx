<template>
  <form class="login-form" autocomplete="on" @submit.prevent="handleSubmit">
    <div class="form-group">
      <label class="form-label" for="idCard">账号</label>
      <div class="login-input-wrapper">
        <input
          id="idCard"
          v-model.trim="formData.idCard"
          type="text"
          class="form-input"
          placeholder="请输入身份证号"
          autocomplete="username"
          required
        />
        <User class="input-icon" :size="18" />
      </div>
    </div>

    <div class="form-group">
      <label class="form-label" for="password">密码</label>
      <div class="login-input-wrapper">
        <input
          id="password"
          v-model="formData.password"
          :type="showPassword ? 'text' : 'password'"
          class="form-input"
          placeholder="请输入密码"
          autocomplete="current-password"
          required
        />
        <Lock class="input-icon" :size="18" />
        <button
          type="button"
          class="password-toggle"
          :aria-label="showPassword ? '隐藏密码' : '显示密码'"
          @click="showPassword = !showPassword"
        >
          <component :is="showPassword ? Hide : View" :size="18" />
        </button>
      </div>
    </div>

    <div class="form-options">
      <label class="checkbox-wrapper">
        <input v-model="formData.remember" type="checkbox" />
        <span class="checkbox-custom">
          <Check :size="12" />
        </span>
        <span class="checkbox-label">记住账号</span>
      </label>
    </div>

    <button type="submit" class="submit-btn" :disabled="loading">
      <span>{{ loading ? '身份验证中...' : '登录' }}</span>
      <svg v-if="loading" class="submit-spinner" viewBox="0 0 24 24" fill="none" aria-hidden="true">
        <circle
          cx="12"
          cy="12"
          r="9"
          stroke="currentColor"
          stroke-width="2.5"
          stroke-dasharray="42"
          stroke-dashoffset="16"
          stroke-linecap="round"
        />
      </svg>
    </button>
  </form>
</template>

<script setup lang="ts">
import { reactive, ref } from 'vue'
import { Check, Hide, Lock, User, View } from '@element-plus/icons-vue'

export interface LoginFormData {
  idCard: string
  password: string
  remember: boolean
}

defineProps<{
  loading?: boolean
}>()

const emit = defineEmits<{
  submit: [data: LoginFormData]
}>()

const showPassword = ref(false)
const formData = reactive<LoginFormData>({
  idCard: localStorage.getItem('login_id_card') || '',
  password: '',
  remember: !!localStorage.getItem('login_id_card'),
})

const handleSubmit = () => {
  emit('submit', { ...formData })
}
</script>

<style lang="scss" scoped>
.login-form {
  width: 100%;
}

.form-group {
  margin-bottom: 1.5rem;
}

.form-label {
  display: block;
  margin-bottom: 0.625rem;
  color: var(--login-text);
  font-size: 0.8125rem;
  font-weight: 600;
}

.login-input-wrapper {
  position: relative;
}

.input-icon {
  position: absolute;
  left: 1rem;
  top: 50%;
  width: 18px;
  height: 18px;
  color: var(--login-muted);
  pointer-events: none;
  transform: translateY(-50%);
  transition: color 0.25s ease;
}

.login-input-wrapper:focus-within .input-icon {
  color: var(--login-primary);
}

.form-input {
  width: 100%;
  height: 48px;
  box-sizing: border-box;
  padding: 0 3rem 0 2.75rem;
  border: 1px solid var(--login-input-border, rgba(255, 255, 255, 0.12));
  border-radius: 12px;
  outline: none;
  background: var(--login-input-bg, rgba(8, 11, 18, 0.5));
  color: var(--login-text);
  font: inherit;
  transition:
    border-color 0.22s ease,
    box-shadow 0.22s ease,
    background 0.22s ease;

  &::placeholder {
    color: var(--login-muted);
    opacity: 0.78;
  }

  &:hover {
    border-color: var(--login-input-hover-border, rgba(255, 255, 255, 0.24));
  }

  &:focus {
    border-color: var(--login-primary);
    background: var(--login-input-focus-bg, rgba(11, 16, 28, 0.76));
    box-shadow: 0 0 0 3px var(--login-focus-ring, rgba(59, 130, 246, 0.2));
  }
}

.password-toggle {
  position: absolute;
  right: 0.25rem;
  top: 50%;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  width: 44px;
  height: 44px;
  border: 0;
  background: transparent;
  color: var(--login-muted);
  cursor: pointer;
  transform: translateY(-50%);

  &:hover {
    color: var(--login-primary);
  }

  :deep(svg) {
    width: 18px;
    height: 18px;
  }
}

.form-options {
  display: flex;
  align-items: center;
  justify-content: space-between;
  margin-bottom: 2rem;
}

.checkbox-wrapper {
  display: inline-flex;
  align-items: center;
  gap: 0.5rem;
  cursor: pointer;

  input {
    position: absolute;
    width: 1px;
    height: 1px;
    opacity: 0;
  }
}

input:focus-visible + .checkbox-custom {
  outline: 2px solid var(--login-primary);
  outline-offset: 3px;
}

.checkbox-custom {
  display: inline-flex;
  width: 18px;
  height: 18px;
  align-items: center;
  justify-content: center;
  border: 1px solid var(--login-checkbox-border, rgba(148, 163, 184, 0.45));
  border-radius: 5px;
  background: var(--login-checkbox-bg, rgba(6, 14, 34, 0.56));
  color: #ffffff;
  transition:
    border-color 0.2s ease,
    background 0.2s ease;

  svg {
    width: 12px;
    height: 12px;
    opacity: 0;
    transform: scale(0.5);
    transition: all 0.2s ease;
  }
}

input:checked + .checkbox-custom {
  border-color: var(--login-primary);
  background: var(--login-primary);

  svg {
    opacity: 1;
    transform: scale(1);
  }
}

.checkbox-label {
  color: var(--login-muted);
  font-size: 0.8125rem;
}

.submit-btn {
  position: relative;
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
}

.password-toggle:focus-visible,
.submit-btn:focus-visible {
  outline: 2px solid var(--login-primary);
  outline-offset: 2px;
}

.submit-spinner {
  position: absolute;
  right: 18px;
  width: 20px;
  height: 20px;
  animation: spin 0.75s linear infinite;
}

@keyframes spin {
  to {
    transform: rotate(360deg);
  }
}

@media (prefers-reduced-motion: reduce) {
  .input-icon,
  .form-input,
  .checkbox-custom svg,
  .submit-btn {
    transition: none;
  }

  .submit-btn:hover:not(:disabled) {
    transform: none;
  }

  .submit-spinner {
    animation: none;
  }
}
</style>
