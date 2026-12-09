export const formatInt = (value: number | null | undefined): string =>
  Number(value || 0).toLocaleString('zh-CN')

export const formatCompact = (value: number | null | undefined): string => {
  const num = Number(value || 0)
  if (!Number.isFinite(num)) return '0'
  const abs = Math.abs(num)
  if (abs >= 1_000_000_000) return `${(num / 1_000_000_000).toFixed(2).replace(/\.?0+$/, '')}B`
  if (abs >= 1_000_000) return `${(num / 1_000_000).toFixed(2).replace(/\.?0+$/, '')}M`
  if (abs >= 10_000) return `${(num / 1_000).toFixed(1).replace(/\.0$/, '')}K`
  if (abs >= 1_000) return `${(num / 1_000).toFixed(2).replace(/\.?0+$/, '')}K`
  return String(Math.round(num))
}

export const formatDuration = (ms: number | null | undefined): string => {
  const value = Number(ms || 0)
  if (!Number.isFinite(value) || value <= 0) return '0ms'
  if (value < 1000) return `${Math.round(value)}ms`
  if (value < 60_000) return `${(value / 1000).toFixed(2).replace(/\.?0+$/, '')}s`
  const minutes = Math.floor(value / 60_000)
  const seconds = Math.round((value % 60_000) / 1000)
  return seconds > 0 ? `${minutes}m ${seconds}s` : `${minutes}m`
}

export const formatShortDate = (day: string): string => {
  if (!day) return ''
  const parts = day.split('-')
  if (parts.length === 3) return `${parts[1]}/${parts[2]}`
  return day
}

export const formatPercent = (part: number, total: number): string => {
  if (!total || total <= 0) return '0%'
  const pct = (part / total) * 100
  if (pct > 0 && pct < 0.1) return '<0.1%'
  return `${pct.toFixed(1).replace(/\.0$/, '')}%`
}

export const MODEL_COLORS = [
  '#2563eb',
  '#0ea5e9',
  '#6366f1',
  '#10b981',
  '#f59e0b',
  '#ec4899',
] as const

export const getModelColor = (index: number): string =>
  MODEL_COLORS[index % MODEL_COLORS.length]!
