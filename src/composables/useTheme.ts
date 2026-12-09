import { computed, nextTick, ref } from 'vue'

export type ThemeMode = 'light' | 'dark' | 'system'
type ResolvedThemeMode = 'light' | 'dark'

export type ThemeTransitionOrigin =
  | MouseEvent
  | {
      clientX?: number
      clientY?: number
      currentTarget?: EventTarget | null
      target?: EventTarget | null
    }
  | HTMLElement
  | boolean
  | null
  | undefined

interface ViewTransitionHandle {
  ready: Promise<void>
  finished: Promise<void>
  skipTransition?: () => void
}

type DocumentWithViewTransition = Document & {
  startViewTransition?: (callback: () => void | Promise<void>) => ViewTransitionHandle
}

const STORAGE_KEY = 'app_theme_mode'

const themeMode = ref<ThemeMode>('light')
const resolvedThemeMode = ref<ResolvedThemeMode>('light')
const themePageOverride = ref<'auth' | null>(null)

let mediaQueryList: MediaQueryList | null = null
let isInitialized = false
let transitionCounter = 0
let cleanupTimerId: number | null = null
let activeViewTransition: ViewTransitionHandle | null = null

const isThemeMode = (value: string | null): value is ThemeMode =>
  value === 'light' || value === 'dark' || value === 'system'

const readStoredThemeMode = (): ThemeMode => {
  if (typeof window === 'undefined') return 'light'
  const storedTheme = window.localStorage.getItem(STORAGE_KEY)
  return isThemeMode(storedTheme) ? storedTheme : 'light'
}

const getResolvedTheme = (): ResolvedThemeMode => {
  if (themeMode.value === 'system') {
    const prefersDark =
      typeof window !== 'undefined' &&
      window.matchMedia?.('(prefers-color-scheme: dark)').matches
    return prefersDark ? 'dark' : 'light'
  }
  return themeMode.value
}

const syncTarget = (target: HTMLElement | null, resolvedTheme: ResolvedThemeMode) => {
  if (!target) return
  target.dataset.theme = resolvedTheme
  target.dataset.themeMode = themeMode.value
  target.classList.remove('app-theme-light', 'app-theme-dark')
  target.classList.add(`app-theme-${resolvedTheme}`)
}

const syncTheme = (): ResolvedThemeMode => {
  if (typeof document === 'undefined') return 'light'

  const userResolvedTheme = getResolvedTheme()
  const resolvedTheme = themePageOverride.value === 'auth' ? 'light' : userResolvedTheme
  const isDark = resolvedTheme === 'dark'
  const root = document.documentElement
  const app = document.getElementById('app')

  resolvedThemeMode.value = resolvedTheme

  syncTarget(root, resolvedTheme)
  syncTarget(document.body, resolvedTheme)
  syncTarget(app, resolvedTheme)

  root.classList.toggle('dark', isDark)
  root.style.colorScheme = resolvedTheme

  return resolvedTheme
}

const resolveArcOrigin = (origin?: ThemeTransitionOrigin): { x: number; y: number } => {
  if (typeof window === 'undefined') return { x: 0, y: 0 }

  if (origin instanceof HTMLElement) {
    const rect = origin.getBoundingClientRect()
    return { x: rect.left + rect.width / 2, y: rect.top + rect.height / 2 }
  }

  if (origin && typeof origin === 'object') {
    const hasPointer =
      typeof origin.clientX === 'number' &&
      typeof origin.clientY === 'number' &&
      (origin.clientX !== 0 || origin.clientY !== 0)

    if (hasPointer) {
      return { x: origin.clientX as number, y: origin.clientY as number }
    }

    const el =
      origin.currentTarget instanceof HTMLElement
        ? origin.currentTarget
        : origin.target instanceof HTMLElement
          ? origin.target
          : null

    if (el) {
      const rect = el.getBoundingClientRect()
      return { x: rect.left + rect.width / 2, y: rect.top + rect.height / 2 }
    }
  }

  const fallbackToggle =
    document.querySelector<HTMLElement>('.sidebar-theme-switch') ??
    document.querySelector<HTMLElement>('.sidebar-theme-dock .theme-switch') ??
    document.querySelector<HTMLElement>('.horizon-theme-btn')

  if (fallbackToggle) {
    const rect = fallbackToggle.getBoundingClientRect()
    if (rect.width > 0 && rect.height > 0) {
      return { x: rect.left + rect.width / 2, y: rect.top + rect.height / 2 }
    }
  }

  return { x: Math.max(window.innerWidth - 72, 24), y: 40 }
}

const clearTransitionClasses = (sequenceId: number) => {
  if (sequenceId !== transitionCounter || typeof document === 'undefined') return
  const root = document.documentElement
  const halo = document.querySelector<HTMLElement>('.theme-arc-halo')
  root.classList.remove('is-theme-sweeping')
  delete root.dataset.themeTarget
  halo?.classList.remove('is-sweeping')
}

const runArcThemeTransition = (
  applyChange: () => void,
  origin?: ThemeTransitionOrigin
) => {
  if (typeof window === 'undefined' || typeof document === 'undefined') {
    applyChange()
    return
  }

  const prevResolved = resolvedThemeMode.value
  const root = document.documentElement
  const sequenceId = ++transitionCounter
  activeViewTransition?.skipTransition?.()
  activeViewTransition = null
  if (cleanupTimerId !== null) window.clearTimeout(cleanupTimerId)
  cleanupTimerId = null
  clearTransitionClasses(sequenceId)

  const { x, y } = resolveArcOrigin(origin)
  const maxR = Math.hypot(
    Math.max(x, window.innerWidth - x),
    Math.max(y, window.innerHeight - y)
  )
  const endR = Math.round(maxR * 1.06 + 110)
  const startR = Math.round(Math.min(maxR, 360))

  root.style.setProperty('--vt-x', `${Math.round(x)}px`)
  root.style.setProperty('--vt-y', `${Math.round(y)}px`)
  root.style.setProperty('--vt-r', `${startR}px`)
  root.style.setProperty('--vt-end', `${endR}px`)
  root.style.setProperty('--arc-p', '0')

  if (origin === false) {
    applyChange()
    return
  }

  const nextResolved = (() => {
    const projected = getResolvedTheme()
    return themePageOverride.value === 'auth' ? 'light' : projected
  })()

  if (nextResolved === prevResolved) {
    applyChange()
    return
  }

  const halo = document.querySelector<HTMLElement>('.theme-arc-halo')
  root.dataset.themeTarget = nextResolved
  const docWithVT = document as DocumentWithViewTransition

  if (
    typeof docWithVT.startViewTransition === 'function' &&
    window.CSS?.supports('selector(::view-transition-new(root))') &&
    window.CSS?.supports('clip-path', 'circle(0px at 50% 50%)')
  ) {
    root.classList.add('is-theme-sweeping')
    try {
      const transition = docWithVT.startViewTransition(async () => {
        if (sequenceId !== transitionCounter) return
        applyChange()
        await nextTick()
      })
      activeViewTransition = transition

      halo?.classList.add('is-sweeping')
      let usingFallback = false
      void transition.ready.catch(() => {
        usingFallback = true
        clearTransitionClasses(sequenceId)
      })

      transition.finished
        .catch(() => undefined)
        .finally(() => {
          if (activeViewTransition === transition) activeViewTransition = null
          if (!usingFallback) clearTransitionClasses(sequenceId)
        })

      cleanupTimerId = window.setTimeout(() => {
        clearTransitionClasses(sequenceId)
      }, 900)
      return
    } catch {
      root.classList.remove('is-theme-sweeping')
    }
  }

  applyChange()
  clearTransitionClasses(sequenceId)
}

export const setThemePageOverride = (override: 'auth' | null) => {
  if (themePageOverride.value === override) return
  themePageOverride.value = override
  syncTheme()
}

const handleSystemThemeChange = () => {
  if (themeMode.value === 'system') {
    syncTheme()
  }
}

const handleStorageThemeChange = (event: StorageEvent) => {
  if (event.key !== STORAGE_KEY) return
  themeMode.value = isThemeMode(event.newValue) ? event.newValue : 'light'
  syncTheme()
}

export const initTheme = () => {
  if (typeof window === 'undefined') return

  themeMode.value = readStoredThemeMode()
  syncTheme()

  if (isInitialized) return
  isInitialized = true

  mediaQueryList = window.matchMedia?.('(prefers-color-scheme: dark)') ?? null
  if (mediaQueryList?.addEventListener) mediaQueryList.addEventListener('change', handleSystemThemeChange)
  else mediaQueryList?.addListener(handleSystemThemeChange)
  window.addEventListener('storage', handleStorageThemeChange)
}

export const refreshTheme = () => {
  syncTheme()
}

export const useTheme = () => {
  const setThemeMode = (mode: ThemeMode, origin?: ThemeTransitionOrigin) => {
    const commitMode = () => {
      themeMode.value = mode
      if (typeof window !== 'undefined') {
        window.localStorage.setItem(STORAGE_KEY, mode)
      }
      syncTheme()
    }

    themeMode.value = mode
    runArcThemeTransition(commitMode, origin)
  }

  const toggleTheme = (origin?: ThemeTransitionOrigin) => {
    const nextMode: ThemeMode = getResolvedTheme() === 'dark' ? 'light' : 'dark'
    setThemeMode(nextMode, origin)
  }

  return {
    themeMode,
    resolvedThemeMode,
    isDark: computed(() => resolvedThemeMode.value === 'dark'),
    setThemeMode,
    toggleTheme,
  }
}
