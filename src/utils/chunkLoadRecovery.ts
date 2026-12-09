const CHUNK_LOAD_RECOVERY_KEY = 'chunk-load-recovery'
const CHUNK_LOAD_RECOVERY_QUERY = '__chunk_reload'
const CHUNK_LOAD_ERROR_PATTERN =
  /Failed to fetch dynamically imported module|Importing a module script failed|error loading dynamically imported module|Unable to preload CSS/i

export const isChunkLoadError = (error: unknown): boolean =>
  CHUNK_LOAD_ERROR_PATTERN.test(error instanceof Error ? error.message : String(error))

export const clearChunkLoadRecovery = (): void => {
  try {
    window.sessionStorage.removeItem(CHUNK_LOAD_RECOVERY_KEY)
  } catch {
    // 某些内网浏览器会禁用 sessionStorage，不影响正常路由。
  }

  const currentUrl = new URL(window.location.href)
  if (!currentUrl.searchParams.has(CHUNK_LOAD_RECOVERY_QUERY)) return

  currentUrl.searchParams.delete(CHUNK_LOAD_RECOVERY_QUERY)
  window.history.replaceState(window.history.state, '', currentUrl)
}

export const recoverFromChunkLoadError = (error: unknown): boolean => {
  if (!isChunkLoadError(error)) return false

  try {
    if (window.sessionStorage.getItem(CHUNK_LOAD_RECOVERY_KEY)) return true
    window.sessionStorage.setItem(CHUNK_LOAD_RECOVERY_KEY, '1')
  } catch {
    // sessionStorage 不可用时仍允许刷新，以获取最新入口文件。
  }

  const entryUrl = new URL(import.meta.env.BASE_URL, window.location.origin)
  entryUrl.searchParams.set(CHUNK_LOAD_RECOVERY_QUERY, Date.now().toString())
  window.location.replace(entryUrl)
  return true
}
