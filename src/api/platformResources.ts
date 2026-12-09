import { compactPayload, ntPost, type NtApiResponse } from '@/api/ntApi'

export type AuditStatus = '00' | '01' | '02' | '03' | '04' | '05' | '06'
export type ResourceType = 'skill' | 'mcp' | 'officer'

export interface PageQuery {
  dept_audit_status?: AuditStatus
  super_audit_status?: AuditStatus
  creator_id?: number
  is_public?: boolean
  keyword?: string
  page?: number
  limit?: number
}

export interface PageResult<T> {
  list: T[]
  total: number
}

export interface SkillItem {
  id: number
  skill_code: string
  skill_name: string
  description?: string
  skill_type?: string
  skill_url?: string
  is_public?: boolean
  creator_id?: number
  dept_audit_status?: AuditStatus
  super_audit_status?: AuditStatus
  [key: string]: unknown
}

export interface SkillCreatePayload {
  skill_code: string
  skill_name: string
  description?: string
  skill_type?: string
  skill_url?: string
  is_public?: boolean
}

export type SkillUpdatePayload = Partial<Omit<SkillCreatePayload, 'skill_code'>> & { id: number }

export interface McpItem {
  id: number
  service_code: string
  service_name: string
  service_url: string
  description?: string
  service_type?: string
  protocol_type?: 'streamableHttp' | 'sse' | string
  category?: string
  tags?: unknown
  config?: unknown
  tools?: unknown[]
  tools_count?: number
  is_public?: boolean
  creator_id?: number
  dept_audit_status?: AuditStatus
  super_audit_status?: AuditStatus
  [key: string]: unknown
}

export interface McpCreatePayload {
  service_code: string
  service_name: string
  service_url: string
  description?: string
  api_key?: string
  service_type?: string
  protocol_type?: 'streamableHttp' | 'sse' | string
  category?: string
  tags?: unknown
  config?: unknown
  tools?: unknown[]
  is_public?: boolean
}

export type McpUpdatePayload = Partial<Omit<McpCreatePayload, 'service_code'>> & { id: number }

export interface OfficerItem {
  id: number
  officer_code: string
  officer_name: string
  description?: string
  avatar_url?: string
  systemPrompt?: string
  is_public?: boolean
  creator_id?: number
  use_count?: number
  last_used_time?: string
  dept_audit_status?: AuditStatus
  super_audit_status?: AuditStatus
  [key: string]: unknown
}

export interface OfficerCreatePayload {
  officer_code: string
  officer_name: string
  description?: string
  avatar_url?: string
  systemPrompt?: string
  is_public?: boolean
}

export type OfficerUpdatePayload = Partial<Omit<OfficerCreatePayload, 'officer_code'>> & {
  id: number
}

export interface AuditPayload {
  id: number
  audit_status: '02' | '03' | '05' | '06'
  audit_remark?: string
}

export interface OfficerResourceItem {
  id: number
  officer_id: number
  resource_type: 'SKILL' | 'MCP'
  resource_id: number
  sort_order?: number
  config_override?: unknown
  status?: string
  resource_name?: string
  resource_code?: string
}

export interface AuthorizationItem {
  resource_type: ResourceType
  resource_id: number
  user_id: number
  auth_type?: 'read' | 'write' | string
  status?: string
  resource_name?: string
  resource_code?: string
  [key: string]: unknown
}

export interface AuthorizableResource {
  resource_type: ResourceType
  resource_id: number
  resource_name: string
  resource_code: string
  description?: string
  is_public?: boolean
  creator_id?: number
}

export interface ConversationMessage {
  role: string
  content: unknown
  timestamp?: string
}

const post = <T>(endpoint: string, payload: object = {}): Promise<NtApiResponse<T>> =>
  ntPost<T>(endpoint, compactPayload(payload as Record<string, unknown>))

const idRequest = (endpoint: string, id: number) => post(endpoint, { id })

export const skillApi = {
  create: (payload: SkillCreatePayload) => post<{ id: number }>('/skill_create', payload),
  update: (payload: SkillUpdatePayload) => post('/skill_update', payload),
  delete: (id: number) => idRequest('/skill_delete', id),
  list: (query: PageQuery = {}) => post<PageResult<SkillItem>>('/skill_list', query),
  applyPublish: (id: number) => idRequest('/skill_applyPublish', id),
  reapplyPublish: (id: number) => idRequest('/skill_reapplyPublish', id),
  audit: (payload: AuditPayload) => post('/skill_audit', payload),
  applyRemove: (id: number) => idRequest('/skill_applyRemove', id),
  auditRemove: (payload: AuditPayload) => post('/skill_auditRemove', payload),
}

export const mcpApi = {
  create: (payload: McpCreatePayload) => post<{ id: number }>('/mcp_create', payload),
  update: (payload: McpUpdatePayload) => post('/mcp_update', payload),
  get: (id: number) => idRequest('/mcp_get', id) as Promise<NtApiResponse<McpItem>>,
  list: (query: PageQuery = {}) => post<PageResult<McpItem>>('/mcp_list', query),
  delete: (id: number) => idRequest('/mcp_delete', id),
  applyPublish: (id: number) => idRequest('/mcp_applyPublish', id),
  reapplyPublish: (id: number) => idRequest('/mcp_reapplyPublish', id),
  audit: (payload: AuditPayload) => post('/mcp_audit', payload),
  applyRemove: (id: number) => idRequest('/mcp_applyRemove', id),
  auditRemove: (payload: AuditPayload) => post('/mcp_auditRemove', payload),
}

export const officerApi = {
  create: (payload: OfficerCreatePayload) => post<{ id: number }>('/officer_create', payload),
  update: (payload: OfficerUpdatePayload) => post('/officer_update', payload),
  delete: (id: number) => idRequest('/officer_delete', id),
  list: (query: PageQuery = {}) => post<PageResult<OfficerItem>>('/officer_list', query),
  applyPublish: (id: number) => idRequest('/officer_applyPublish', id),
  reapplyPublish: (id: number) => idRequest('/officer_reapplyPublish', id),
  audit: (payload: AuditPayload) => post('/officer_audit', payload),
  applyRemove: (id: number) => idRequest('/officer_applyRemove', id),
  auditRemove: (payload: AuditPayload) => post('/officer_auditRemove', payload),
  addResource: (payload: {
    officer_id: number
    resource_type: 'SKILL' | 'MCP'
    resource_id: number
    sort_order?: number
    config?: unknown
  }) => post('/officer_addResource', payload),
  removeResource: (payload: {
    officer_id: number
    resource_type: 'SKILL' | 'MCP'
    resource_id: number
  }) => post('/officer_removeResource', payload),
  getResources: (officer_id: number) =>
    post<{ list: OfficerResourceItem[] }>('/officer_getResources', { officer_id }),
  saveMessages: (payload: {
    account: string
    sessionId: string
    message?: Omit<ConversationMessage, 'timestamp'>
    messages?: Array<Omit<ConversationMessage, 'timestamp'>>
    officer_id?: number
    title?: string
    ip?: string
  }) => post<{ account: string; sessionId: string; msgCount: number }>('/officer_saveMsg', payload),
  loadMessages: (payload: {
    account?: string
    sessionId?: string
    officer_id?: number
    limit?: number
  }) =>
    post<{
      account: string
      sessionId: string
      officer_id?: number
      title?: string
      messages: ConversationMessage[]
      count: number
    }>('/officer_loadMsgs', payload),
  clearSession: (payload: { account: string; sessionId: string; officer_id?: number }) =>
    post('/officer_clearSession', payload),
  recordCall: (payload: {
    officer_id: number
    user_id?: number
    account?: string
    skill_id?: number
    request_content?: unknown
    response_content?: unknown
    external_url?: string
    status?: string
    error_message?: string
    duration_ms?: number
    request_ip?: string
  }) => post<{ officer_id: number }>('/officer_recordCall', payload),
  getStat: (
    payload: {
      type?: 'hot' | 'latest' | 'all'
      creator_id?: number
      limit?: number
    } = {},
  ) => post<{ list: OfficerItem[] }>('/officer_getStat', payload),
}

export const authorizationApi = {
  grant: (payload: {
    resource_type: ResourceType
    resource_id: number
    user_id: number
    auth_target_type?: 'user' | 'dept'
    auth_type?: 'read' | 'write'
    status?: '00' | '01'
    expire_time?: string
  }) => post('/auth_grant', payload),
  revoke: (payload: { resource_type: ResourceType; resource_id: number; user_id: number }) =>
    post('/auth_revoke', payload),
  list: (payload: { resource_type?: ResourceType; resource_id?: number; user_id?: number } = {}) =>
    post<{ list: AuthorizationItem[] }>('/auth_list', payload),
  resources: (resource_type?: ResourceType) =>
    post<{ list: AuthorizableResource[] }>('/auth_resources', { resource_type }),
}
