<script setup lang="ts">
import { useTheme } from '@/composables/useTheme'

const { isDark, toggleTheme } = useTheme()

const handleToggle = (event: MouseEvent) => {
  toggleTheme(event)
}
</script>

<template>
  <button
    type="button"
    class="usage-theme-toggle"
    :class="{ 'usage-theme-toggle--dark': isDark }"
    :aria-label="isDark ? '切换至浅色主题' : '切换至深色主题'"
    :title="isDark ? '切换至浅色主题' : '切换至深色主题'"
    @click="handleToggle"
  >
    <span class="usage-theme-toggle__icon" aria-hidden="true">
      <svg v-if="isDark" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.85" stroke-linecap="round" stroke-linejoin="round">
        <path d="M21 12.79A9 9 0 1 1 11.21 3 7 7 0 0 0 21 12.79z" />
      </svg>
      <svg v-else viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.85" stroke-linecap="round" stroke-linejoin="round">
        <circle cx="12" cy="12" r="4" />
        <path d="M12 2v2M12 20v2M4.93 4.93l1.41 1.41M17.66 17.66l1.41 1.41M2 12h2M20 12h2M6.34 17.66l-1.41 1.41M19.07 4.93l-1.41 1.41" />
      </svg>
    </span>
    <span class="usage-theme-toggle__label">{{ isDark ? '深色' : '浅色' }}</span>
  </button>
</template>

<style scoped>
.usage-theme-toggle {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  height: 36px;
  padding: 0 13px;
  border-radius: 999px;
  border: 1px solid var(--fg-glass-border);
  background: var(--fg-glass-strong);
  color: var(--fg-text-sub);
  font: inherit;
  font-size: 13px;
  font-weight: 600;
  cursor: pointer;
  backdrop-filter: blur(16px);
  -webkit-backdrop-filter: blur(16px);
  transition:
    border-color 180ms ease,
    color 180ms ease,
    background-color 180ms ease,
    transform 180ms cubic-bezier(0.22, 1, 0.36, 1),
    box-shadow 180ms ease;
}

.usage-theme-toggle:hover {
  color: var(--fg-text-main);
  border-color: var(--fg-glass-border-strong);
  box-shadow: 0 6px 18px var(--fg-accent-soft);
}

.usage-theme-toggle:active {
  transform: scale(0.97);
}

.usage-theme-toggle__icon {
  width: 15px;
  height: 15px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  color: var(--fg-accent);
  transition: transform 280ms cubic-bezier(0.22, 1, 0.36, 1);
}

.usage-theme-toggle:hover .usage-theme-toggle__icon {
  transform: rotate(16deg) scale(1.06);
}

.usage-theme-toggle__icon svg {
  width: 15px;
  height: 15px;
}

@media (prefers-reduced-motion: reduce) {
  .usage-theme-toggle,
  .usage-theme-toggle__icon {
    transition: none;
  }
}
</style>
