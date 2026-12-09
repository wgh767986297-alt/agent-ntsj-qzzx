# 阶段 0：源码与环境评估

评估日期：2026-11-12。仅克隆到临时目录阅读，未执行参考仓库脚本。仓库提交是评估时的快照。

| 仓库 | 快照 / 技术栈 | 可参考部分 | 授权与风险 | 本地构建 |
|---|---|---|---|---|
| [darven-cs/desktop-pet](https://github.com/darven-cs/desktop-pet) | `9ae46c1`；Tauri 2、Vue 3、TS；17 个前端文件、18 个 Rust 源文件 | 透明窗口、`startDragging`、原生右键菜单组织 | README 写 MIT，但快照没有根目录 `LICENSE`；GIF 明示网络收集。未复制代码或素材。AI、记忆、剪贴板轮询超出本项目边界 | `npm ci --ignore-scripts`、`npm run build` 通过；Rust/窗口未构建。npm 审计报告 10 项依赖问题 |
| [powerycy/desktop-cat](https://github.com/powerycy/desktop-cat) | `46f6d42`；Tauri 2、Vue 3、Pinia | 逐帧动画、透明区域处理思路 | 根目录为 Non-Commercial Source License，不能当作 MIT 复用；业务包含强制休息功能 | 未构建 |
| [CooperJiang/tauri-vue-template](https://github.com/CooperJiang/tauri-vue-template) | `d346944`；Tauri 2、Vue 3、TS | 工程结构、窗口和托盘思路 | 根目录 MIT；模板模块较多，本项目不直接复制 | 未构建 |
| [Cor72/Kagami-desktop-vpet](https://github.com/Cor72/Kagami-desktop-vpet) | `321bd7d`；Tauri 2、Vue 3、Live2D | 后续体验阶段可评估 | 快照未见根目录许可证；Live2D 资源另有授权风险 | 未构建，且不属于 MVP |

## 本机环境

- Windows 10 Home 22H2，build 19045，x64。未测试 Windows 11。
- Node.js 24.19.0、npm 11.17.0 可用；WebView2 Runtime 文件存在于 Microsoft EdgeWebView 安装目录。
- 初始环境没有 Rust/Cargo，也未发现 Visual Studio C++ Build Tools。已从 Rust 官方下载并安装 `rustc 1.99.1`；首次 `cargo check` 因 `link.exe` 缺失失败。已启动微软官方 Build Tools 安装器，仍需确认其安装结果。
- Tauri 官方要求 Windows 开发具备 Microsoft C++ Build Tools、WebView2 和 Rust：[前置要求](https://v2.tauri.app/start/prerequisites/)。
- 本项目此前有独立的 `desktop/` Electron 雏形；其实现与本任务 Tauri 2 技术选型不符。新工程放在 `desktop-pet/`，Web 项目未改动。

## 复用结论

选择新建精简 Tauri 2 工程，只参考源码结构和 API 使用方式。原因是首选仓库的 AI 模块占比较大，且代码许可文件与素材再分发授权均无法从仓库快照确认。现阶段素材仅使用本项目已跟踪的 PNG 作为临时占位；最终发行前应由项目方确认素材权利或替换原创素材。
