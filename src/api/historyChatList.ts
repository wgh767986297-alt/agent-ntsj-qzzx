import { compactPayload, ntPost } from '@/api/ntApi'
import { getCurrentAccount } from '@/utils/auth'
import { getClientIp } from '@/utils/clientIp'

const withClientIp = async <T extends Record<string, unknown>>(payload: T) => ({
  ...payload,
  ip: await getClientIp(),
})

export const insertMsg = async (
  account: string,
  sessionId: string,
  title: string,
  content: string,
  qaCount: number,
) =>
  ntPost(
    '/insertMsg',
    await withClientIp({ account, sessionId, title, content, qaCount, validity: 1 }),
  )

export const deleteLogicMsg = async (account: string, sessionId: string) =>
  ntPost('/deleteLogicMsg', { account, sessionId })

export const selectByIdMsg = async (
  account: string,
  sessionId?: string,
  page?: number,
  pageSize?: number,
) => {
  return ntPost<unknown[]>(
    '/selectByIdMsg',
    compactPayload({ account, sessionId, page, pageSize }),
  )
}

export const updateMsg = async (
  account: string,
  sessionId: string,
  title: string,
  content: string,
  qaCount: number,
) => ntPost('/updateMsg', { account, sessionId, title, content, qaCount, validity: 1 })

export const historyServices = {
  insertMsg,
  deleteLogicMsg,
  selectByIdMsg,
  updateMsg,
  getAccount: getCurrentAccount,
}
