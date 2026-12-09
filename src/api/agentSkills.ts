import axios, { AxiosError } from 'axios'

export interface AgentSkill {
  name: string
  description: string
  category: string
}

interface SkillCategory {
  category: string
  skills: AgentSkill[]
  count: number
}

interface SkillsListResponse {
  page: number
  page_size: number
  total: number
  total_pages: number
  categories: SkillCategory[]
  skilllist: string[]
  categorylist: string[]
}

export interface SkillTemplateResponse {
  download_url: string
  filename: string
}

export interface SkillUploadResponse {
  status: 'success'
  message: string
  skill_name: string
  path: string
}

const client = axios.create({
  baseURL: import.meta.env.VITE_CHAT_API_BASE || '/chatApi',
  timeout: 30000,
})

const getErrorMessage = (error: unknown): string => {
  if (error instanceof AxiosError) {
    const detail = (error.response?.data as { detail?: string | { msg: string }[] } | undefined)?.detail
    if (Array.isArray(detail)) return detail.map((item) => item.msg).join('；')
    if (typeof detail === 'string') return detail
  }
  return error instanceof Error ? error.message : '技能接口请求失败'
}

export const validateSkillZip = async (file: File): Promise<string> => {
  if (!file.name.toLowerCase().endsWith('.zip')) throw new Error('请选择 .zip 技能包')
  if (file.size === 0) throw new Error('技能包不能为空')

  let paths: string[]
  try {
    const { default: JSZip } = await import('jszip')
    const zip = await JSZip.loadAsync(file)
    paths = Object.keys(zip.files).filter((path) => !path.endsWith('/'))
  } catch {
    throw new Error('压缩包损坏或格式无效')
  }

  const folders = new Set(paths.map((path) => path.split('/')[0]))
  if (folders.size !== 1 || paths.some((path) => !path.includes('/'))) {
    throw new Error('压缩包顶层只能有一个技能文件夹')
  }
  const skillName = [...folders][0]
  const required = ['handler.py', 'prompt.md', 'manifest.yaml']
  const missing = required.filter((name) => !paths.includes(`${skillName}/${name}`))
  if (missing.length) throw new Error(`技能包缺少必需文件：${missing.join('、')}`)
  return skillName
}

export const agentSkillApi = {
  async listAll(): Promise<AgentSkill[]> {
    const skills: AgentSkill[] = []
    let page = 1
    let totalPages = 1
    while (page <= totalPages) {
      const { data } = await client.get<SkillsListResponse>('/skills_list', {
        params: { page, page_size: 100 },
      })
      skills.push(...data.categories.flatMap((group) => group.skills))
      totalPages = data.total_pages
      page += 1
    }
    return skills.filter((skill) => !skill.name.startsWith('_'))
  },
  async getTemplate(): Promise<SkillTemplateResponse> {
    const { data } = await client.get<SkillTemplateResponse>('/get_skill_template')
    return data
  },
  async upload(file: File): Promise<SkillUploadResponse> {
    const formData = new FormData()
    formData.append('file', file)
    try {
      const { data } = await client.post<SkillUploadResponse>('/upload_skill', formData)
      return data
    } catch (error) {
      throw new Error(getErrorMessage(error))
    }
  },
}
