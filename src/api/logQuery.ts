import { compactPayload, ntPost } from '@/api/ntApi'

export interface LoginLogItem {
  id?: string
  account?: string
  username?: string
  loginip?: string
  logindate?: string
  logintype?: string
  status?: string
}

export interface ConversationLogItem {
  id?: string
  session_id?: string
  sessionId?: string
  account?: string
  user_account?: string
  title?: string
  content?: string
  ip?: string
  create_time?: string
  update_time?: string
  createTime?: string
  updateTime?: string
}

export interface LoginLogQueryParams {
  account?: string
  loginip?: string
  startTime?: string
  endTime?: string
}

export interface ConversationLogQueryParams {
  account?: string
  sessionId?: string
  startTime?: string
  endTime?: string
  limit?: number
}

export interface ConversationStatsQuery {
  start_time: string
  end_time: string
  name?: string
}

export const getLoginLogs = async (params: LoginLogQueryParams = {}) => {
  const response = await ntPost('/getLoginLog', compactPayload(params as Record<string, unknown>))
  return Array.isArray(response.logList) ? (response.logList as LoginLogItem[]) : []
}

export const getConversationLogs = async (params: ConversationLogQueryParams = {}) => {
  const response = await ntPost<ConversationLogItem[]>(
    '/selectByIdMsg',
    compactPayload(params as Record<string, unknown>),
  )
  return Array.isArray(response.data) ? response.data : []
}

export const getConversationStats = async (params: ConversationStatsQuery) => {
  const response = await ntPost<Record<string, number>>(
    '/getHhxx',
    compactPayload(params as unknown as Record<string, unknown>),
  )
  return response.data || {}
}
