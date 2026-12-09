# 情指助手桌宠（阶段 1 MVP 源码）

独立 Windows 桌面客户端。单击宠物后通过设置中选定的浏览器打开现有 Web 问答地址；Web 登录与问答继续在浏览器内完成。

## 环境

Windows 10 22H2 / Windows 11 x64；Node.js 20.19+ 或 22.12+、Rust MSVC 工具链、Microsoft C++ Build Tools（含 Desktop development with C++）。详见 [Tauri 前置要求](https://v2.tauri.app/start/prerequisites/)。NSIS 安装包内含离线 WebView2 安装器，客户端安装时无需连接外网，安装包会相应增大。

安装 Build Tools 后重新打开终端；若 `cargo check` 仍找不到 `link.exe`，在 Visual Studio 的 x64 Native Tools 命令提示符中运行下列命令。

## 运行与构建

```powershell
cd desktop-pet
npm install
npm run build
npm run tauri dev
npm run tauri build -- --bundles nsis
```

安装包预期输出在 `src-tauri/target/release/bundle/nsis/`，实际结果以构建验证为准。

## 内网安装与更新

网页“系统设置 → 桌宠联动”会检测本机桌宠是否正在运行。开启联动时会尝试通过 `qzzxpet://open` 启动已安装的桌宠；浏览器可能询问是否允许打开外部程序。未连接时可下载并安装桌宠，安装完成后安装器会启动程序。网页无法直接判断未连接的原因是“未安装”还是“已安装但未运行”。

首次发布及每次桌宠更新时，在项目根目录运行 `tools/build-desktop-pet-release.ps1`。脚本使用 `desktop-pet/.release-secrets/updater.key` 签名，输出 `output/desktop-pet-release/`，其中 `setup.exe` 是网页下载入口，`latest.json` 是桌宠更新清单，`releases/<版本>/` 存放签名对应的版本安装包。将该输出目录内容复制到实际监听 `10.36.9.182:861` 的 Nginx `/desktop-pet/` location 所指目录；先复制安装包，最后替换 `latest.json`。861 端口单独使用桌宠更新服务证书，原 Web 服务的 860 端口证书保持不变。

桌宠在启动后约 10 秒检查更新，此后每 30 分钟检查一次。新版本必须提高 `tauri.conf.json`、`Cargo.toml`、`package.json` 中的版本号，并使用同一私钥签名；私钥不进入仓库，需安全备份。`0.2.2` 起更新器内置专用根证书，Nginx 须使用由该根证书签发、包含 `10.36.9.182` IP SAN 的服务端证书，客户端无需修改 Windows 证书设置。已安装的 `0.2.0` 或 `0.2.1` 需要手动安装一次 `0.2.2` 或更新版；旧版 `0.1.0` 也没有更新能力。

## 使用

右击宠物或托盘图标打开设置。默认问答网址为 `https://10.36.9.182:860`，使用 Windows 系统默认浏览器打开。也可选 Edge、Chrome、Firefox 或自选 `.exe`。HTTPS 地址无需额外配置；使用 HTTP 内网地址时打开“允许 HTTP 内网地址”开关，程序会自动从项目地址提取协议、主机和端口作为精确允许来源。

启动桌宠后，正式地址 `https://10.36.9.182:860` 和本地开发地址 `http://127.0.0.1:5173` 的 Web 问答会通过本机 `ws://127.0.0.1:47653` 发送状态。默认显示对讲机动作。单独的“你好”“您好”“hello”等问候词触发一次敬礼，随后进入研判。研判至少显示 2.2 秒，回答完成后恢复待命。通信只传递状态，不传递问题、答案或登录信息。

宠物支持单击打开、拖动、自定义右键菜单、托盘显示/隐藏、模式切换和 80%～150% 缩放。首次安装默认使用 `float` 悬浮置顶模式；`desktop` 会尝试挂载到 Explorer WorkerW 桌面层，使普通窗口覆盖桌宠、返回桌面后仍能看到；挂载失败会回退到 `float`。位置、模式和浏览器设置保存在用户应用配置目录。

程序为单实例运行：重复打开时不会创建第二个桌宠，而会重新显示已运行的窗口。Windows 登录后自动启动默认开启，用户可在“桌宠设置”中关闭。NSIS 安装器会创建开始菜单和桌面快捷方式，卸载时会同步移除桌面快捷方式。

定稿动作素材位于 `public/pets/companion/`：`idle.gif`（默认对讲机）、`greeting.gif`（手动循环敬礼）、`analyzing.gif`（翻书研判）、`explaining.gif`（讲解说明）。问答敬礼使用 `greeting-once.gif`，与原敬礼素材的帧和时长相同，关闭了循环。已同步桌面“初版定稿”中的四个修正版，警号均为 060110。研判为左侧矮书摞、蓝色和酒红色两本交替取阅的 6 秒循环，包含快速翻页、视线跟随和眨眼。素材均使用透明背景并保留人物内部白色细节。

右击宠物后，在“动作选择”中点击上述四个动作即可切换，并持续播放所选动作；选择“跟随问答自动切换”可恢复问答联动。手动选择仅在本次程序运行期间有效，重启后默认跟随问答。

当前透明像素只做主体点击判定，尚未实现窗口级鼠标穿透。自定义浏览器会收到 URL 参数，但不同品牌是否复用现有窗口需逐个实测。WorkerW 在不同 Windows 版本、Explorer 重启和多显示器环境下的稳定性仍需继续验证。

源码选择、测试状态与限制见 [参考评估](docs/reference-evaluation.md)、[测试记录](docs/test-plan.md) 和 [桌面层 PoC](docs/windows-layer-poc.md)。
