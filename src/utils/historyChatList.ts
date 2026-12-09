import { historyServices } from '@/api/historyChatList'
import type { Message } from '@/types/chat'

interface HistoryRecord {
  id?: string | number
  session_id?: string | number
  sessionId?: string | number
  sessionID?: string | number
  sessionid?: string | number
  account?: string | number
  user_account?: string | number
  userAccount?: string | number
  username?: string | number
  user?: string | number
  title?: string
  content?: string
  create_time?: string | number
  update_time?: string | number
  updateTime?: string | number
}

interface HistoryResponse {
  code?: string | number
  status?: string
  message?: string
  data?: HistoryRecord | HistoryRecord[] | null
  totalPage?: number
}

const readString = (value: unknown): string =>
  typeof value === 'string' || typeof value === 'number' ? String(value).trim() : ''

const formatBackendTime = (time: string | number): string => {
  if (!time) return ''
  const value = String(time)

  if (/^\d{14}$/.test(value)) {
    return `${value.slice(4, 6)}月${value.slice(6, 8)}日 ${value.slice(8, 10)}:${value.slice(10, 12)}:${value.slice(12, 14)}`
  }

  const timestamp = Number(value)
  const date = Number.isNaN(timestamp) ? new Date(value) : new Date(timestamp)
  if (Number.isNaN(date.getTime())) return value

  const month = String(date.getMonth() + 1).padStart(2, '0')
  const day = String(date.getDate()).padStart(2, '0')
  const hours = String(date.getHours()).padStart(2, '0')
  const minutes = String(date.getMinutes()).padStart(2, '0')
  const seconds = String(date.getSeconds()).padStart(2, '0')
  return `${month}月${day}日 ${hours}:${minutes}:${seconds}`
}

const parseBackendTime = (time?: string | number): number => {
  if (!time) return Date.now()
  const value = String(time)
  if (/^\d{14}$/.test(value)) {
    const parsed = new Date(
      Number(value.slice(0, 4)),
      Number(value.slice(4, 6)) - 1,
      Number(value.slice(6, 8)),
      Number(value.slice(8, 10)),
      Number(value.slice(10, 12)),
      Number(value.slice(12, 14)),
    ).getTime()
    return Number.isNaN(parsed) ? Date.now() : parsed
  }
  const numeric = Number(value)
  const parsed = Number.isNaN(numeric) ? new Date(value).getTime() : new Date(numeric).getTime()
  return Number.isNaN(parsed) ? Date.now() : parsed
}

const serializeMessages = (messages: Message[]): string => JSON.stringify(messages)

const deserializeMessages = (content: string): Message[] => {
  try {
    const parsed: unknown = JSON.parse(content)
    return Array.isArray(parsed) ? (parsed as Message[]) : []
  } catch {
    return []
  }
}

const countQaMessages = (messages: Message[]): number =>
  messages.filter((message) => message.role === 'user').length

const isAccountValue = (value: string, item: HistoryRecord, account: string): boolean => {
  const accountValues = [
    account,
    item.account,
    item.user_account,
    item.userAccount,
    item.username,
    item.user,
  ]
    .map(readString)
    .filter(Boolean)
  return accountValues.includes(value)
}

const getSessionIdFromRecord = (item: HistoryRecord, account: string, fallbackId = ''): string => {
  const explicitSessionId =
    readString(item.session_id) ||
    readString(item.sessionId) ||
    readString(item.sessionID) ||
    readString(item.sessionid)
  if (explicitSessionId) return explicitSessionId

  const fallback = readString(fallbackId)
  if (fallback && !isAccountValue(fallback, item, account)) return fallback

  const legacyId = readString(item.id)
  return legacyId && !isAccountValue(legacyId, item, account) ? legacyId : ''
}

const generateTitle = (messages: Message[]): string => {
  const firstUserMessage = messages.find((message) => message.role === 'user')
  if (!firstUserMessage) return '新对话'
  return firstUserMessage.content.length > 20
    ? `${firstUserMessage.content.slice(0, 20)}...`
    : firstUserMessage.content
}

const ensureSuccess = (response: unknown, fallbackMessage: string) => {
  const result = response as { code?: string | number; status?: string; message?: string } | null
  if (result?.code !== undefined && String(result.code) !== '200') {
    throw new Error(result.message || fallbackMessage)
  }
  if (result?.status && !['success', 'succeed'].includes(result.status)) {
    throw new Error(result.message || fallbackMessage)
  }
}

const hasHistoryData = (response: HistoryResponse) =>
  (!response.status || ['success', 'succeed'].includes(response.status)) && response.data

const failedInsertIds = new Set<string>()
const persistedContents = new Map<string, string>()
const saveQueues = new Map<string, Promise<unknown>>()

export const saveConversation = async (data: {
  id: string
  user: string
  title: string
  messages: Message[]
  createdAt: number
  updatedAt: number
}) => {
  const content = serializeMessages(data.messages)
  const title = data.title || generateTitle(data.messages)
  const qaCount = countQaMessages(data.messages)
  const previous = saveQueues.get(data.id) || Promise.resolve()
  const save = previous
    .catch(() => undefined)
    .then(async () => {
      const account = historyServices.getAccount()
      const isInsert = data.messages.length === 0 || failedInsertIds.has(data.id)
      if (!isInsert && persistedContents.get(data.id) === content) return { saved: false }

      try {
        const response = isInsert
          ? await historyServices.insertMsg(account, data.id, title, content, qaCount)
          : await historyServices.updateMsg(account, data.id, title, content, qaCount)
        ensureSuccess(response, '历史对话保存失败')
        if (isInsert) failedInsertIds.delete(data.id)
        persistedContents.set(data.id, content)
        return { saved: true }
      } catch (error) {
        if (isInsert) failedInsertIds.add(data.id)
        throw error
      }
    })

  saveQueues.set(data.id, save)
  try {
    return await save
  } finally {
    if (saveQueues.get(data.id) === save) saveQueues.delete(data.id)
  }
}

export const deleteConversation = async (id: string) => {
  const account = historyServices.getAccount()
  const response = await historyServices.deleteLogicMsg(account, id)
  ensureSuccess(response, '删除历史对话失败')
  failedInsertIds.delete(id)
  persistedContents.delete(id)
  return { success: true }
}

export const updateConversation = async (data: {
  id: string
  title?: string
  messages?: Message[]
}) => {
  const previous = saveQueues.get(data.id) || Promise.resolve()
  const update = previous
    .catch(() => undefined)
    .then(async () => {
      const account = historyServices.getAccount()
      const messages = data.messages || (await getConversation(data.id))?.messages
      if (!messages) throw new Error('未找到对话内容，无法更新')

      const content = serializeMessages(messages)
      const response = await historyServices.updateMsg(
        account,
        data.id,
        data.title || generateTitle(messages),
        content,
        countQaMessages(messages),
      )
      ensureSuccess(response, '对话更新失败')
      persistedContents.set(data.id, content)
      return { success: true }
    })

  saveQueues.set(data.id, update)
  try {
    return await update
  } finally {
    if (saveQueues.get(data.id) === update) saveQueues.delete(data.id)
  }
}

export const getConversationList = async (page: number, pageSize: number) => {
  const account = historyServices.getAccount()
  const response = (await historyServices.selectByIdMsg(account, undefined, page, pageSize)) as HistoryResponse

  if (!hasHistoryData(response)) return { items: [], totalPage: 0 }
  const list = Array.isArray(response.data) ? response.data : []

  const items = list.flatMap((item) => {
    const sessionId = getSessionIdFromRecord(item, account)
    if (!sessionId) return []
    const messages = deserializeMessages(item.content || '[]')
    return [
      {
        id: sessionId,
        user: account,
        title: item.title || '未知对话',
        messages,
        createdAt: parseBackendTime(item.create_time),
        updatedAt: parseBackendTime(item.update_time || item.updateTime),
        displayTime: formatBackendTime(
          item.update_time || item.updateTime || item.create_time || '',
        ),
      },
    ]
  })
  return { items, totalPage: response.totalPage ?? 0 }
}

export const getConversation = async (id: string) => {
  const account = historyServices.getAccount()
  const requestId = readString(id)
  if (!requestId || requestId === account) return null

  const previousContent = persistedContents.get(requestId)
  const response = (await historyServices.selectByIdMsg(account, requestId)) as HistoryResponse
  if (!hasHistoryData(response)) return null

  const record = Array.isArray(response.data) ? response.data[0] : response.data
  if (!record) return null

  const messages = deserializeMessages(record.content || '[]')
  if (!saveQueues.has(requestId) && persistedContents.get(requestId) === previousContent) {
    persistedContents.set(requestId, serializeMessages(messages))
  }

  return {
    id: getSessionIdFromRecord(record, account, requestId) || requestId,
    user: account,
    title: record.title || '未知对话',
    messages,
    createdAt: parseBackendTime(record.create_time),
    updatedAt: parseBackendTime(record.update_time || record.updateTime),
  }
}

export { formatBackendTime }
