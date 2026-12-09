# 旧版 Electron 试验目录

此目录是此前的试验代码，已由项目要求的 Tauri 2 工程 [`../desktop-pet/`](../desktop-pet/README.md) 取代。请使用新目录开发与构建。

# 情指助手桌宠

Windows 桌面入口。单击数字人会在设置的浏览器中打开本项目问答页；登录和问答仍由 Web 项目完成。

## 开发运行

1. 在项目根目录运行 `npm run dev`，启动 Web 项目。
2. 在 `desktop` 目录运行 `npm install` 和 `npm start`。
3. 右击数字人或托盘图标，打开「设置」，填写实际部署地址并选择浏览器。

默认地址为 `http://localhost:5173/`，默认浏览器为 Microsoft Edge。支持 Chrome、指定 `.exe` 和系统默认浏览器。首次访问问答页时按现有 Web 登录流程登录。

## Windows 安装包

在 `desktop` 目录运行 `npm run dist`，输出在 `desktop/dist`。

数字人素材来自本项目 `src/assets/icons/chat/icon-chat-assistant6.png`，复制为 `desktop/assets/pet.png`。替换时保持 PNG 透明背景即可。
