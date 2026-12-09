# 阶段 0/1 验证记录

日期：2026-11-12。测试系统：Windows 10 Home 22H2，build 19045，x64（1920x1080，96 DPI / 100%）。

| 项目 | 命令或方法 | 结果 |
|---|---|---|
| Tauri 环境检查 | `npm run tauri info` | 已通过：WebView2 157.0.4341.42、Visual Studio 生成工具 2022（含 Win10SDK 10.0.19041）、rustc/cargo 1.99.1（`stable-x86_64-pc-windows-msvc`）、Node 24.19.0 / npm 11.17.0 |
| 前端类型检查与构建 | `npm run build` | 已通过：`vue-tsc --noEmit && vite build` 生成 `dist/` |
| Rust 代码格式 | `cargo fmt -- --check` | 已通过 |
| Rust 编译检查 | `cargo check` | 已通过（0 warnings） |
| Rust 单元测试 | `cargo test` | 已通过（3 passed, 0 failed：`rejects_untrusted_schemes_and_credentials`、`http_requires_exact_explicit_origin`、`validates_browser_mode_and_scale`） |
| Release 与 NSIS 打包 | `npm run tauri build -- --bundles nsis`（本机经 `127.0.0.1:10808` 代理下载 NSIS 工具） | 已通过：生成 `src-tauri/target/release/qzzx-desktop-pet.exe` 与 `src-tauri/target/release/bundle/nsis/情指助手桌宠_0.1.0_x64-setup.exe`（2.47 MiB） |
| Release 窗口启动与配置恢复 | 直接启动 `qzzx-desktop-pet.exe` 并以 Win32 `EnumWindows` 检查窗口句柄 | 已通过：默认启动在右下角 `(1680,780)`、`180x180`、`Visible=True`、`Topmost=False`，`桌宠设置` 初始 `Visible=False`；写入 `settings.json`（`float`、`1.2`、`lastPosition=(500,300)`）重启后验证 `Rect=(500,300,716,516)`、`Size=216x216`、`Topmost=True`；修复了 WebView2 预热后前端早于 `setup()` 调用 `get_settings` 的 `AppState` 竞态 panic |
| 点击/拖动/右键菜单/托盘 | Windows 桌面交互实操 | 未验证（需人工鼠标操作：单击、拖动 >=8px 防误触、右键菜单、托盘显示/隐藏/退出） |
| Chrome/Edge/Firefox/自定义启动 | 实机点击打开浏览器 | 未完成全流程点击验证（已确认本机注册表与磁盘存在 `msedge.exe` 与 `chrome.exe`，未安装 `firefox.exe`；需人工在设置页切换并点击测试打开） |
| 设置页 UI 保存与 HTTP 白名单 | 设置窗口表单实操 | 未人工操作 UI 验证（URL 与 HTTP 同源校验已通过 Rust 单元测试） |
| NSIS 安装/卸载运行 | 双击安装包实机安装与卸载 | 未验证（仅验证生成安装包文件） |
| WorkerW 真桌面层 | Win10/Win11 专项 PoC | 未实现；界面与菜单标明“桌面模式（普通窗口回退）” |
| Windows 11 / 多显示器 / DPI | 对应设备实测 | 未测试 |

测试时可先直接运行 `src-tauri/target/release/qzzx-desktop-pet.exe` 或通过 NSIS 安装包安装后，逐项记录实际浏览器进程、点击拖动体验、托盘菜单交互与卸载结果。不能以构建成功替代人工交互验收。
