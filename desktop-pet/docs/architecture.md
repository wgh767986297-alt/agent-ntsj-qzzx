# MVP 架构

```text
Vue 宠物窗口 / 设置窗口
  → Tauri invoke（仅固定命令）
  → Rust 配置、窗口、浏览器启动
  → 用户指定浏览器 → 现有 Web 问答

Web 问答页
  → 127.0.0.1:47653 WebSocket（仅接受 5173 端口来源）
  → Rust 状态校验 → Tauri 窗口事件
  → idle / greeting / thinking / answering / explaining / error 动作
```

- `src/App.vue`：宠物的点击/拖动阈值、问答状态 GIF、设置表单和错误提示。只接收动作状态，不读取问题或答案内容。
- `src/native.ts`：前端与受控 Rust Command 的类型化桥接。启动命令不接受 URL 或程序路径参数。
- `src-tauri/src/settings.rs`：用户配置目录中的 JSON 持久化；缺失字段用默认值迁移。
- `src-tauri/src/browser.rs`：URL/路径验证、注册表和安装目录查找、品牌浏览器启动。
- `src-tauri/src/pet_bridge.rs`：本机 WebSocket 服务，限制端口、Origin、消息大小和允许的状态。
- `src-tauri/src/lib.rs`：窗口模式、缩放、位置、原生右键菜单和托盘。

桌面层 WorkerW 挂载尚未激活。当前 `desktop` 模式执行普通非置顶回退，见 `windows-layer-poc.md`。
