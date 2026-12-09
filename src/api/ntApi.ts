import axios, { AxiosError } from 'axios'
import { getAuthToken, handleAuthExpired, isAuthExpiredResponse } from '@/utils/auth'

export type NtApiStatus = 'succeed' | 'error' | string

export interface NtApiResponse<T = unknown> {
  status?: NtApiStatus
  message?: string
  data?: T
  result?: T
  [key: string]: unknown
}

const ntApi = axios.create({
  baseURL: import.meta.env.VITE_PARSE_API_URL || '/serverApi',
  timeout: 30000,
  headers: {
    'Content-Type': 'application/json',
  },
})

const getErrorMessage = (error: unknown) => {
  if (error instanceof AxiosError) {
    const message = (error.response?.data as NtApiResponse | undefined)?.message
    return message || error.message || '请求失败'
  }

  return error instanceof Error ? error.message : '请求失败'
}

export async function ntPost<T = unknown>(
  endpoint: string,
  payload: object = {},
  requiresAuth = true,
): Promise<NtApiResponse<T>> {
  const body: Record<string, unknown> = { ...payload }

  if (requiresAuth) {
    const token = getAuthToken()
    if (!token) {
      handleAuthExpired('登录状态已失效，请重新登录')
      throw new Error('登录状态已失效，请重新登录')
    }
    body.token = token
  }

  try {
    const response = await ntApi.post<NtApiResponse<T>>(endpoint, body)
    const data = response.data || {}

    if (isAuthExpiredResponse(data, response.status)) {
      handleAuthExpired(data.message || '登录状态已失效，请重新登录')
      throw new Error(data.message || '登录状态已失效，请重新登录')
    }

    if (data.status && data.status !== 'succeed' && data.status !== 'success') {
      throw new Error(data.message || '操作失败')
    }

    return data
  } catch (error) {
    const response = error instanceof AxiosError ? error.response : undefined
    if (isAuthExpiredResponse(response?.data, response?.status)) {
      handleAuthExpired(
        (response?.data as NtApiResponse | undefined)?.message || '登录状态已失效，请重新登录',
      )
    }
    throw new Error(getErrorMessage(error))
  }
}

export const compactPayload = <T extends Record<string, unknown>>(payload: T) =>
  Object.fromEntries(
    Object.entries(payload).filter(
      ([, value]) => value !== undefined && value !== null && value !== '',
    ),
  )

export default ntApi
