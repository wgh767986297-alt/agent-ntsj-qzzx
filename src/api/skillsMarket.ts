import axios from 'axios'

export interface SkillApiItem {
  name: string
  description?: string
  category?: string
  id?: string
  enabled?: boolean
}

const skillsApi = axios.create({
  timeout: 15000,
  headers: { 'Content-Type': 'application/json' },
  withCredentials: true,
})

let cachedSkills: SkillApiItem[] | null = null
let preloadPromise: Promise<void> | null = null

export const preloadSkillsCache = async (): Promise<void> => {
  if (cachedSkills) return
  if (preloadPromise) return preloadPromise

  preloadPromise = (async () => {
    try {
      const apiUrl = import.meta.env.VITE_API_URL || ''
      const url = `${apiUrl}/api/skills/list`
      const response = await skillsApi.get(url)
      if (response.data?.data) {
        cachedSkills = response.data.data
      } else if (Array.isArray(response.data)) {
        cachedSkills = response.data
      }
    } catch (error) {

      cachedSkills = []
    }
  })()

  return preloadPromise
}

export const searchCachedSkills = async (
  query: string,
  limit = 5,
): Promise<SkillApiItem[]> => {
  await preloadSkillsCache()
  if (!cachedSkills || cachedSkills.length === 0) return []

  const q = query.toLowerCase()
  return cachedSkills
    .filter(
      (skill) =>
        skill.name?.toLowerCase().includes(q) ||
        skill.description?.toLowerCase().includes(q) ||
        skill.category?.toLowerCase().includes(q),
    )
    .slice(0, limit)
}

export const getCachedSkillItems = async (): Promise<SkillApiItem[]> => {
  await preloadSkillsCache()
  return cachedSkills || []
}
