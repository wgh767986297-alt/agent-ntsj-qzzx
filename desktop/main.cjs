const { app, BrowserWindow, Menu, Tray, dialog, ipcMain, screen, nativeImage, shell } = require('electron')
const { spawn } = require('node:child_process')
const fs = require('node:fs')
const path = require('node:path')

const DEFAULT_SETTINGS = { url: 'http://localhost:5173/', browser: 'edge', browserPath: '' }
const ASSET = path.join(__dirname, 'assets', 'pet.png')
let petWindow
let settingsWindow
let tray
let settings

function settingsPath() {
  return path.join(app.getPath('userData'), 'settings.json')
}

function loadSettings() {
  try {
    return { ...DEFAULT_SETTINGS, ...JSON.parse(fs.readFileSync(settingsPath(), 'utf8')) }
  } catch {
    return { ...DEFAULT_SETTINGS }
  }
}

function validateSettings(value) {
  if (!value || typeof value !== 'object') throw new Error('设置内容无效')
  const url = new URL(value.url)
  if (!['http:', 'https:'].includes(url.protocol)) throw new Error('项目地址必须是 HTTP 或 HTTPS 地址')
  if (!['edge', 'chrome', 'custom', 'default'].includes(value.browser)) throw new Error('浏览器类型无效')
  const browserPath = typeof value.browserPath === 'string' ? value.browserPath.trim() : ''
  if (value.browser === 'custom' && (!path.isAbsolute(browserPath) || !fs.existsSync(browserPath))) {
    throw new Error('请选择有效的浏览器程序')
  }
  return { url: url.href, browser: value.browser, browserPath }
}

function findBrowser(browser) {
  const filename = browser === 'edge' ? 'msedge.exe' : 'chrome.exe'
  const folders = browser === 'edge'
    ? [process.env['PROGRAMFILES(X86)'], process.env.PROGRAMFILES, process.env.LOCALAPPDATA]
    : [process.env.PROGRAMFILES, process.env['PROGRAMFILES(X86)'], process.env.LOCALAPPDATA]
  const suffix = browser === 'edge' ? path.join('Microsoft', 'Edge', 'Application', filename) : path.join('Google', 'Chrome', 'Application', filename)
  return folders.filter(Boolean).map((folder) => path.join(folder, suffix)).find((candidate) => fs.existsSync(candidate))
}

async function openChat() {
  try {
    const target = validateSettings(settings)
    if (target.browser === 'default') {
      await shell.openExternal(target.url)
      return { ok: true }
    }
    const executable = target.browser === 'custom' ? target.browserPath : findBrowser(target.browser)
    if (!executable) throw new Error(`未找到${target.browser === 'edge' ? 'Edge' : 'Chrome'}，请在设置中选择浏览器程序`)
    await new Promise((resolve, reject) => {
      const child = spawn(executable, [target.url], { detached: true, stdio: 'ignore', windowsHide: false })
      child.once('error', reject)
      child.once('spawn', () => { child.unref(); resolve() })
    })
    return { ok: true }
  } catch (error) {
    const message = error instanceof Error ? error.message : '无法打开浏览器'
    dialog.showErrorBox('打开问答页失败', message)
    return { ok: false, message }
  }
}

function openSettings() {
  if (settingsWindow && !settingsWindow.isDestroyed()) {
    settingsWindow.focus()
    return
  }
  settingsWindow = new BrowserWindow({
    width: 480, height: 330, resizable: false, minimizable: false,
    title: '桌宠设置', autoHideMenuBar: true,
    webPreferences: { preload: path.join(__dirname, 'preload.cjs'), contextIsolation: true, nodeIntegration: false, sandbox: true },
  })
  settingsWindow.loadFile(path.join(__dirname, 'settings.html'))
  settingsWindow.on('closed', () => { settingsWindow = null })
}

function openMenu() {
  Menu.buildFromTemplate([
    { label: '打开情指助手', click: openChat },
    { label: '设置', click: openSettings },
    { type: 'separator' },
    { label: '退出', click: () => app.quit() },
  ]).popup({ window: petWindow })
}

function createPet() {
  const { workArea } = screen.getPrimaryDisplay()
  petWindow = new BrowserWindow({
    width: 180, height: 235, x: workArea.x + workArea.width - 205,
    y: workArea.y + workArea.height - 260, transparent: true, frame: false,
    alwaysOnTop: true, skipTaskbar: true, resizable: false, hasShadow: false,
    webPreferences: { preload: path.join(__dirname, 'preload.cjs'), contextIsolation: true, nodeIntegration: false, sandbox: true },
  })
  petWindow.loadFile(path.join(__dirname, 'pet.html'))
  petWindow.on('closed', () => { petWindow = null })
}

function createTray() {
  tray = new Tray(nativeImage.createFromPath(ASSET).resize({ width: 16, height: 16 }))
  tray.setToolTip('情指助手桌宠')
  tray.setContextMenu(Menu.buildFromTemplate([
    { label: '打开情指助手', click: openChat },
    { label: '设置', click: openSettings },
    { label: '退出', click: () => app.quit() },
  ]))
  tray.on('double-click', openChat)
}

if (!app.requestSingleInstanceLock()) {
  app.quit()
} else {
  app.on('second-instance', () => petWindow?.focus())
  app.whenReady().then(() => {
    settings = loadSettings()
    ipcMain.handle('open-chat', openChat)
    ipcMain.on('open-menu', openMenu)
    ipcMain.handle('get-settings', () => settings)
    ipcMain.handle('save-settings', (_event, value) => {
      try {
        const next = validateSettings(value)
        fs.writeFileSync(settingsPath(), JSON.stringify(next, null, 2), 'utf8')
        settings = next
        return { ok: true }
      } catch (error) {
        return { ok: false, message: error instanceof Error ? error.message : '保存失败' }
      }
    })
    ipcMain.handle('choose-browser', async () => {
      const result = await dialog.showOpenDialog(settingsWindow, {
        title: '选择浏览器程序', properties: ['openFile'], filters: [{ name: '程序', extensions: ['exe'] }],
      })
      return result.canceled ? '' : result.filePaths[0]
    })
    ipcMain.on('close-settings', () => settingsWindow?.close())
    createPet()
    createTray()
  })
  app.on('window-all-closed', () => {})
}
