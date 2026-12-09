export type BrowserType = 'system' | 'chrome' | 'edge' | 'firefox' | 'custom'
export type WindowMode = 'desktop' | 'float'
export type PetAction = 'idle' | 'greeting' | 'explaining' | 'thinking'

export interface PetSettings {
  targetUrl: string
  browserType: BrowserType
  customBrowserPath: string
  allowHttpOrigin: string
  windowMode: WindowMode
  petScale: number
  autoStart: boolean
  lastPosition?: { x: number; y: number }
}

export interface ModeResult {
  mode: WindowMode
  desktopAttached: boolean
  message: string
}
