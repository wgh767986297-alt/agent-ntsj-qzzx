# Windows 桌面层 PoC 与回退

目标是让普通窗口覆盖桌宠，回到桌面仍能看到它。仅 `alwaysOnTop=false` 不能证明窗口真正挂载到了 Explorer 桌面层。

## 本阶段验证范围

- Tauri 窗口配置含透明、无边框、跳过任务栏；Rust 控制置顶切换。
- `float` 使用 `set_always_on_top(true)`。
- `desktop` 已封装 Progman/WorkerW 查找、`SetParent` 挂载、坐标转换和解除挂载；失败时回退 `float`，不再把普通非置顶窗口当作桌面模式。
- `float` 使用 `set_always_on_top(true)`，从 WorkerW 解除后恢复顶层窗口坐标。
- 当前代码已通过 Windows MSVC 编译；仍需在目标 Windows 10/11 版本人工验证 Win+D、Explorer 重启、多显示器和 DPI 切换。

## 桌面层回归清单

Windows Explorer 的 Progman/WorkerW 方案依赖未文档化的窗口层级行为。进入实装前应独立封装 Win32 调用，并在 Windows 10 22H2、Windows 11 多版本上验证：

1. 获取桌面窗口候选，确认其确实属于当前 Explorer；挂载前保存原父窗口和屏幕坐标。
2. 挂载后验证普通窗口可覆盖、桌面可见且宠物仍可点击拖动；切回置顶时解除挂载。
3. 重启 Explorer、改变 DPI/显示器、切换虚拟桌面；失败或窗口句柄失效时解除挂载并回退普通窗口。
4. 退出时还原父窗口和资源；记录 OS build、Explorer 版本与实测截图。

WorkerW 是 Windows 未公开的桌面层行为。若目标系统挂载失败，程序会保存 `float` 回退模式，避免桌宠变成普通窗口后被“显示桌面”隐藏。
