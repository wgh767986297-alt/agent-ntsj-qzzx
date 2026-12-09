import { compactPayload, ntPost } from '@/api/ntApi'

export type AuditStatus = '00' | '01' | '02' | string

export interface AuditUser {
  id: string | number
  name?: string
  idCard?: string
  phone?: string
  company?: string
  department?: string
  role?: string
  shzt?: AuditStatus
  createTime?: string
  updateTime?: string
  isDeleted?: number
}

export interface UserQuery {
  shzt?: AuditStatus
  idCard?: string
  name?: string
}

export const userAuditApi = {
  async getAllUsers(query: UserQuery = {}): Promise<AuditUser[]> {
    const response = await ntPost('/getAllUserXx', compactPayload(query as Record<string, unknown>))
    return Array.isArray(response.userList) ? (response.userList as AuditUser[]) : []
  },

  async updateStatus(id: string | number, shzt: '00' | '01' | '02'): Promise<void> {
    await ntPost('/userSh', { id: Number(id), shzt })
  },

  async delete(id: string | number): Promise<void> {
    await ntPost('/deleteUser', { id: Number(id) })
  },
}
