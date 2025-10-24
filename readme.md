## AutoSwitchKeyboard 需求规格说明书（SRS）

版本：v1.0
最后更新：2025-10-13

## 演示

![演示](img/show.png)

### 1. 背景与目标
AutoSwitchKeyboard 是一个 Windows 平台上的输入法自动切换工具：用户预先配置“软件/进程 ↔ 输入法”的映射，当切换到某个前台窗口（置顶窗口）时，工具自动切换为对应输入法；若无匹配，则切换到默认输入法。目标是减少频繁手动切换输入法的操作，提升输入效率。

### 2. 术语
- 输入法/键盘布局（Input Method/Keyboard Layout，下文简称“输入法”）：在 Windows 下可由 HKL（Keyboard Layout Handle，对应 KLID 字符串，例如 `00000409` 美式英文、`00000804` 简体中文）或 TSF TIP（文本服务框架的输入法配置）标识。
- 前台窗口：当前具有输入焦点的窗口，通常可通过 Win32 API `GetForegroundWindow` 获取。
- 进程名：可执行文件名（例如 `notepad.exe`）。

### 3. 适用范围与目标平台
- 操作系统：Windows 10/11（x64）。
- 权限：默认在标准用户权限下运行，无需管理员权限。
- 运行时：.NET 6/7/8（首选 .NET 8）+ C#，WPF 作为桌面 UI 框架。

### 4. 用户角色
- 普通用户：配置与使用自动切换功能。
- 高级用户：可能导入/导出配置、调试日志、细化匹配规则。

### 5. 核心功能需求
5.1 映射配置管理
- 用户可添加/编辑/删除“应用 ↔ 输入法”的映射。
- 映射字段：
  - processName（必填）：进程名，例如 `notepad.exe`。
  - processPath（可选）：进程完整路径，用于区分同名可执行文件。
  - windowTitlePattern（可选）：窗口标题正则或通配匹配，支持 `.*`。
  - inputMethod（必填）：输入法标识（v1 使用 KLID 字符串形式，如 `00000409`、`00000804`）。
  - imeMode（可选）：IME 模式提示（例如 ImeOn/ImeOff/Direct），用于某些中文输入法的中英切换偏好，v1 以“提示”实现（尽可能设置，不保证所有 IME 支持）。
  - enabled（布尔）：是否启用该条规则。
  - priority（整数）：优先级（数值越大优先级越高）。
  - notes（字符串）：备注。
- 支持规则排序与优先级；匹配时按优先级从高到低评估，命中后即应用。
- 支持导入/导出配置（JSON）。

5.2 后台监控与切换
- 监控当前前台窗口变化：
  - 首选 WinEvent Hook：`SetWinEventHook(EVENT_SYSTEM_FOREGROUND, ...)`。
  - 作为兼容兜底，提供轮询（Timer）方案（默认 300ms）。
- 前台窗口稳定化判断：前台窗口变化时，延迟 switchDelayMs（默认 250ms）再判定，避免频繁抖动。
- 解析前台进程信息：通过 `GetWindowThreadProcessId` 获取 PID，读取可执行名与路径。
- 查找匹配规则：按 priority 和条件（processPath、processName、windowTitlePattern）匹配。
- 切换输入法：
  - v1：通过 `LoadKeyboardLayout`（必要时）与 `ActivateKeyboardLayout` 切换到指定 KLID；或向窗口发送 `WM_INPUTLANGCHANGEREQUEST`。
  - 失败/未安装时：回退到默认输入法并记录日志。

5.3 默认输入法
- 可在设置中指定默认输入法（KLID）。
- 无匹配规则或匹配规则禁用/失败时，切换到默认输入法。

5.4 托盘与启动行为
- 程序启动后最小化至系统托盘，托盘菜单包含：
  - 打开设置
  - 暂停/恢复自动切换
  - 立即切到默认输入法
  - 重新加载配置
  - 开机自启 开/关
  - 帮助/日志目录
  - 退出
- 支持开机自启（HKCU\Software\Microsoft\Windows\CurrentVersion\Run）。

5.5 设置界面（WPF）
- 规则列表（启用状态、进程名/路径、标题匹配、输入法、优先级、备注）。
- 规则编辑弹窗：
  - 选择进程：
    - 从当前运行的进程列表选择（展示进程名、图标、路径）。
    - 或手动浏览选择 exe。
  - 选择输入法：
    - 列出系统已安装键盘布局（KLID + 名称），可即时检测。
  - 标题匹配：支持正则/通配，提供测试按钮。
  - 优先级、启用、备注。
- 全局设置：默认输入法、延迟毫秒数、Hook/轮询模式切换、日志级别、是否开机自启。
- 导入/导出配置按钮。

5.6 日志与诊断
- 日志级别：Error、Warn、Info、Debug。
- 滚动日志文件，默认路径：`%APPDATA%/AutoSwitchKeyboard/logs/`，大小 1MB × 3 轮转。
- 诊断页：展示最近事件（前台窗口变化、匹配规则、切换结果）。

5.7 快捷键（可选 v1.1）
- 全局热键临时切换启用状态。
- 全局热键快速切换到特定输入法或默认输入法。

### 6. 非功能需求
- 性能：
  - 常驻内存占用 < 60MB；
  - 前台切换检测与应用在 200ms 内完成（在 switchDelayMs 之后）。
- 可靠性：
  - 异常不崩溃，自动恢复（如 Hook 失效自动退回轮询）。
- 安全：
  - 不需要管理员权限；
  - 配置与日志仅写入用户目录（HKCU/用户 AppData）。
- 可用性：
  - UI 简洁，支持深浅色主题跟随系统。
- 可维护性：
  - 代码分层：Core（规则、切换器、Win32 封装）、Service（监控）、UI（设置/托盘）。

### 7. 数据模型与配置格式（JSON）
配置文件默认位置：`%APPDATA%/AutoSwitchKeyboard/config.json`

示例：
{
  "defaultInputMethod": "00000409", // 美式英文
  "switchDelayMs": 250,
  "useWinEventHook": true,
  "logLevel": "Info",
  "mappings": [
    {
      "processName": "notepad.exe",
      "processPath": null,
      "windowTitlePattern": ".*",
      "inputMethod": "00000409",
      "imeMode": "Direct",
      "enabled": true,
      "priority": 0,
      "notes": "记事本使用英文"
    },
    {
      "processName": "WeChat.exe",
      "processPath": null,
      "windowTitlePattern": null,
      "inputMethod": "00000804", // 简体中文
      "imeMode": "ImeOn",
      "enabled": true,
      "priority": 10,
      "notes": "微信使用中文"
    }
  ],
  "exclusions": ["mstsc.exe"]
}

字段约束：
- defaultInputMethod：必填，KLID 字符串（长度 8 的十六进制，例如 00000409）。
- inputMethod：同上。
- windowTitlePattern：若为正则需可编译；若为空或省略表示不限制。
- exclusions：黑名单，命中时不进行自动切换。

### 8. 技术方案（Win32 + .NET）
- 前台窗口：`GetForegroundWindow`、`SetWinEventHook`（EVENT_SYSTEM_FOREGROUND）。
- 进程信息：`GetWindowThreadProcessId`，配合 `OpenProcess` + `QueryFullProcessImageNameW` 获取路径。
- 输入法切换：
  - KLID 解析：`LoadKeyboardLayoutW(L"00000409", KLF_ACTIVATE)`；
  - 激活：`ActivateKeyboardLayout(hkl, KLF_SETFORPROCESS)`；
  - 消息：`WM_INPUTLANGCHANGEREQUEST` 作为备选；
  - 读取当前：`GetKeyboardLayout(threadId)`。
- TSF（v1.1 规划）：`ITfInputProcessorProfileMgr` 以 GUID/TIP 切换特定输入法配置。
- 去抖动与节流：`DispatcherTimer`/`System.Timers.Timer` 实现。

常见 KLID 示例：
- 英文（美国）: 00000409
- 简体中文: 00000804
- 日语: 00000411
- 韩语: 00000412

### 9. 交互与流程
9.1 前台切换流程（时序）
1) 监听到前台窗口变化（Hook 或轮询）。
2) 等待 switchDelayMs（可配置）。
3) 获取窗口句柄、PID、进程名、路径、标题。
4) 遍历规则（按优先级），匹配 processPath（若配置）→ processName → windowTitlePattern。
5) 命中：若目标输入法未安装则尝试加载；激活输入法；必要时尝试 ImeOn/ImeOff。
6) 未命中：切换到默认输入法。
7) 记录日志：窗口信息、匹配规则、切换结果、耗时。

9.2 设置与规则编辑流程
1) 打开设置 → 规则列表。
2) 新建/编辑 → 选择进程/路径、输入法、标题匹配、优先级、启用。
3) 保存后立即生效（写入配置并热加载）。

### 10. 错误处理与边界
- UWP/沙盒应用可能限制获取路径或标题，降级仅以进程名匹配。
- 提权边界：切换输入法通常无需管理员；但对高完整性进程（以管理员运行）可能需要进程内线程上下文限制，尝试 `KLF_SETFORPROCESS`，不保证跨完整性级别生效。
- 安全桌面（UAC 提示、锁屏）期间不处理切换。
- 某些第三方输入法可能忽略程序化切换或有独立中英模式，`imeMode` 不保证生效。
- 多桌面/远程桌面会话：仅在当前会话/桌面生效。

### 11. 测试用例（示例）
- 用例 1：未配置任何规则 → 切换任意应用，始终为默认输入法。
- 用例 2：配置 notepad.exe → 00000409；切换到记事本后 250ms 内激活英文。
- 用例 3：配置 WeChat.exe → 00000804；从其他应用切到微信，激活中文。
- 用例 4：窗口标题匹配：仅当标题包含“编辑”时使用中文，其余使用默认。
- 用例 5：黑名单 mstsc.exe：切换到远程桌面时不进行任何切换。
- 用例 6：输入法未安装：规则指向未安装 KLID，程序尝试 `LoadKeyboardLayout`；若失败，回退默认并告警日志。
- 用例 7：暂停自动切换：托盘勾选“暂停”，任何应用切换都不改变输入法。
- 用例 8：开机自启开/关：切换设置后重启系统，验证是否随用户登录启动并驻留托盘。

### 12. 验收标准
- 基本功能：规则命中时自动切换输入法，未命中时切到默认。
- 可靠性：在连续快速切换 50 次窗口中，错误率 < 1%，无崩溃。
- 性能：常驻占用 < 60MB，切换响应如上。
- 可用性：UI 操作直观，无明显卡顿；导入/导出可用。

### 13. 版本规划
- v1.0：KLID 切换、规则/默认、托盘、开机自启、日志、Hook+轮询、导入导出。
- v1.1：TSF TIP 支持、全局热键、规则云备份、多语言 UI。

### 14. 开发注意事项
- 使用 P/Invoke 封装 Win32；避免引入重量级依赖。
- 配置读写需线程安全，热加载时与监控线程解耦。
- UI 与监控解耦，避免阻塞 UI 线程；使用 `ConfigureAwait(false)`。
- 对正则匹配增加编译缓存与超时保障（RegexOptions.Compiled）。

### 15. 目录与文件（建议）
- AutoSwitchKeyboard.sln
- src/
  - AutoSwitchKeyboard.Core/（规则、配置、Win32 封装、切换器）
  - AutoSwitchKeyboard.Service/（监控、Hook/轮询调度）
  - AutoSwitchKeyboard.UI/（WPF 设置与托盘）
  - AutoSwitchKeyboard.Shared/（模型与公共工具）
- docs/（本 SRS、API 说明）
- build/（发布脚本）

附：常用 KLID 与说明请参考微软文档或 `HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\Keyboard Layouts`。
