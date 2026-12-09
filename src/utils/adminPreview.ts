import type { ConversationLogItem, LoginLogItem } from '@/api/logQuery'
import type { ModelConfig } from '@/api/modelManagement'
import type { AuditUser } from '@/api/userAudit'

export const ADMIN_PREVIEW_ENABLED = import.meta.env.DEV

export const previewAuditUsers: AuditUser[] = import.meta.env.DEV ? [
  { id: 'demo-1', name: '演示用户甲', company: '演示单位', department: '业务一组', shzt: '00' },
  { id: 'demo-2', name: '演示用户乙', company: '演示单位', department: '业务二组', shzt: '01' },
  { id: 'demo-3', name: '演示用户丙', company: '演示单位', department: '业务三组', shzt: '02' },
] : []

export const previewLoginLogs: LoginLogItem[] = import.meta.env.DEV ? [
  { id: 'demo-login-1', account: 'demo-1', username: '演示用户甲', loginip: '192.0.2.10', logindate: '20261202091000', status: '01' },
  { id: 'demo-login-2', account: 'demo-2', username: '演示用户乙', loginip: '192.0.2.20', logindate: '20261202091500', status: '02' },
] : []

export const previewConversationLogs: ConversationLogItem[] = import.meta.env.DEV ? [
  {
    sessionId: 'demo-conversation-1',
    account: 'demo-1',
    title: '工作简报演示',
    create_time: '20261202092000',
    update_time: '20261202092500',
    content: JSON.stringify([
      { role: 'user', content: '请整理一份工作简报提纲。' },
      { role: 'assistant', content: '建议按**工作进展、待办事项、下一步安排**组织。' },
    ]),
  },
] : []

export const previewModels: ModelConfig[] = import.meta.env.DEV ? [
  { name: '演示问答模型', apikey: 'demo-key', apibase: 'https://models.example.invalid/v1', model: 'demo-chat' },
  { name: '演示研判模型', apikey: 'demo-key', apibase: 'https://models.example.invalid/v1', model: 'demo-reasoning', enable_thinking: true, admin: true },
] : []
