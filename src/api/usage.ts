import axios from 'axios'

export interface UsageTotals {
  requests: number
  prompt_tokens: number
  completion_tokens: number
  cached_tokens: number
  total_tokens: number
  llm_calls: number
  tool_calls: number
  elapsed_ms: number
  users: number
  avg_tokens_per_request: number
  last_active_at: string | null
}

export interface UsageDay {
  day: string
  requests: number
  prompt_tokens: number
  completion_tokens: number
  total_tokens: number
}

export interface UsageModel {
  model: string
  requests: number
  total_tokens: number
  prompt_tokens: number
  completion_tokens: number
}

export interface UsageRank {
  rank: number
  usr: string
  username: string
  value: number
  requests: number
  total_tokens: number
}

export interface UsageRange {
  start_date: string
  end_date: string
}

export interface UsageMe extends UsageRange {
  usr: string
  username: string
  totals: UsageTotals
  rank: { rank: number; total_users: number; value: number; percentile: number } | null
  by_day: UsageDay[]
  by_model: UsageModel[]
}

export interface UsageOverview extends UsageRange {
  totals: UsageTotals
  by_day: UsageDay[]
  by_model: UsageModel[]
  top_users: UsageRank[]
}

export type UsageSort = 'total_tokens' | 'prompt_tokens' | 'completion_tokens' | 'requests' | 'llm_calls' | 'tool_calls' | 'elapsed_ms'

export interface UsageUser {
  usr: string
  username: string
  requests: number
  prompt_tokens: number
  completion_tokens: number
  cached_tokens: number
  total_tokens: number
  llm_calls: number
  tool_calls: number
  elapsed_ms: number
  last_active_at: string | null
}

export interface UsageSummary extends UsageRange {
  by: UsageSort
  limit: number
  offset: number
  items: UsageUser[]
  totals: UsageTotals
}

export interface UsageDetailItem {
  id: number
  usr: string
  username: string
  session_id: string
  model: string
  prompt_tokens: number
  completion_tokens: number
  cached_tokens: number
  total_tokens: number
  llm_calls: number
  tool_calls: number
  elapsed_ms: number
  source: string
  created_at: string
}

export interface UsageDetail {
  total: number
  page: number
  page_size: number
  items: UsageDetailItem[]
}

const client = axios.create({
  baseURL: import.meta.env.VITE_CHAT_API_BASE || '/chatApi',
  timeout: 30000,
})

client.interceptors.response.use(
  (response) => response,
  (error: unknown) => {
    if (axios.isAxiosError(error)) {
      const detail = error.response?.data?.detail
      if (typeof detail === 'string') return Promise.reject(new Error(detail))
    }
    return Promise.reject(error)
  },
)

export const usageApi = {
  me: (params: UsageRange & { usr: string; username?: string }) =>
    client.get<UsageMe>('/usage/me', { params }).then((response) => response.data),
  overview: (params: UsageRange) =>
    client.get<UsageOverview>('/usage/overview', { params: { ...params, top: 5, is_admin: true } }).then((response) => response.data),
  summary: (params: UsageRange & { keyword?: string; by: UsageSort; limit: number; offset: number }) =>
    client.get<UsageSummary>('/usage/summary', { params: { ...params, is_admin: true } }).then((response) => response.data),
  ranking: (params: UsageRange & { by: UsageSort; limit: number }) =>
    client.get<{ items: UsageRank[] }>('/usage/ranking', { params: { ...params, is_admin: true } }).then((response) => response.data),
  detail: (params: UsageRange & { usr: string; page: number; page_size: number }) =>
    client.get<UsageDetail>('/usage/detail', { params: { ...params, is_admin: true } }).then((response) => response.data),
}
