# 安装、首次使用与故障排查

[返回 README](../README.md) · [兼容性](COMPATIBILITY.md) · [开发与安全说明](PRO.md) · [验证记录](VERIFICATION.md)

**适用版本**：`v0.2.0-beta.1`，Windows 11 x64，DSH Desktop 0.3.x（`engines.dsh: >=0.3.0-rc.1 <0.4.0-0`）。本项目尚未发布到 npm。

> [!IMPORTANT]
> 发布准备期间**没有把这一版安装进你当前的 DSH `desktop` profile**。下面说明依据 DSH 0.3.x 的插件机制编写；真实 profile 安装和界面菜单文案可能随版本略有差异。请先在可丢弃的测试环境试用，不要一开始就授权重要目录或客户资料。

## 1. 准备文件与编译环境

需要：

- 64 位 Windows 11，DSH Desktop 0.3.x，Node.js ≥ 20.18。
- Windows 自带的 .NET Framework 4.x x64 C# 编译器（常规路径为 `%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe`）。
- 可选：npm；若只用 Node，可直接调用下文命令。运行插件本体不需要安装第三方 npm 包。
- 若要新建 Office 文件：**子桌面内**有已激活的桌面版 Microsoft Word、Excel、PowerPoint。仅读取 DOCX/XLSX/PPTX 文字不启动 Office。WPS 未验证。

任选一种取得源码：

```powershell
# 方式 A：Git
git clone https://github.com/luhongjun33-blip/dsh-windows-desktop.git
Set-Location dsh-windows-desktop

# 方式 B：下载 Release 里的源码 ZIP/TGZ 后解压，再进入解压目录
# 解压后在同一目录执行验证
npm test
npm run check
```

`npm run check` 会检查语法、运行 Node 测试，并从本机编译原生辅助程序、运行原生自检。若没有 npm，等价的基础检查可用：

```powershell
node --check pro/index.js
node --check pro/bridge.js
node --check pro/build.js
node --test test/desktop.test.js
node pro/build.js --verify
```

仓库和发布包不包含 `pro/bin/DesktopPro.exe`。首次 `/vdp` 或运行检查时会在本机编译生成它；该目录被 `.gitignore` 排除。请从可信来源取得源码，并核对 Release 校验和。

可选环境探测（**不登录、不连接**）：

```powershell
node pro/build.js --probe
```

预期收到 `connected=false`。`activex=true`、`enabled=true` 等只代表本机探针能读出控件与开关，不代表登录或自动化已经验收。

## 2. 把组合包安装进 DSH

### 方式 A：DSH Desktop 插件页（桌面用户首选）

1. 打开 DSH Desktop 的插件页/插件管理入口。
2. 选择安装组合包或本地插件包，目标指向**解压后的项目目录**（或者 Release 中未安装的原生 `.tgz`）。不要指向 `D:\dsh插件\_packages` 里的旧版压缩包，也不要把二进制手工复制进 `node_modules`。
3. 安装后在插件列表中确认并启用 **`dsh-virtual-desktop-pro`**。显示名可能是 **DSH Windows Desktop** 或旧界面标题 **DSH 虚拟桌面 Pro**；以包名 `dsh-virtual-desktop-pro` 为准。
4. 新开一个 DSH 会话，输入 `/vdp`。若只看到新会话但没有预览窗口，先看下文故障排查。

若插件页要求重启或重新加载，按界面提示操作。不要把当前 `desktop` profile 的目录当成源码 checkout 手工覆盖。

### 方式 B：让 DSH 自己的插件管理工具安装

在能够调用 DSH `plugin_manager` 的宿主中，将目标设为解压目录的绝对路径（或本地 `.tgz` 绝对路径）执行 **install bundle**；确认返回安装/生效状态并启用 `dsh-virtual-desktop-pro`。这是宿主的插件管理操作，不要用普通 shell 改写运行中的 profile。

### 方式 C：其他 profile 的命令行（高级）

在没有被桌面进程独占、且命令可用的测试 profile 中，DSH 0.3.x 的形态是：

```powershell
dsh plugin --profile <profile> add <本地目录或.tgz的绝对路径>
```

参数由 profile 的 pnpm 处理；需要走 npm 源或 git spec 时按该 DSH 版本的插件安装规则提供。当前项目未发布 npm，优先用本地目录/本地包。对正在运行的 `desktop` profile 请使用方式 A 或 B，不要与活跃的 DSH 进程同时修改其依赖。

## 3. 第一次使用（逐项核对）

| 步骤 | 你的动作 | 预期现象 |
| --- | --- | --- |
| 1 | 在 DSH 对话输入 `/vdp` | 出现独立预览窗，状态未连接；模型此时无可用工作通道 |
| 2 | 点「连接本机」，在 Windows 登录界面自己完成登录 | 出现子桌面。策略拒绝或已有其他子桌面时，程序报错并停止 |
| 3 | 点「工作面板路径」，在**子桌面**的 Windows 资源管理器地址栏打开提示的同一份 `DesktopPro.exe` | 子桌面中出现工作面板；主桌面不应该被当成工作面板 |
| 4 | 在工作面板点「选择文件夹并配对」，选一个**测试用普通项目文件夹** | 预览窗从“未连接/未配对”变为手动控制；优先用本地固定磁盘上的非根目录、非链接目录 |
| 5 | 在预览窗点「交给 AI」 | 当前对话获得授权；空闲约 10 分钟后过期，期间每次新任务会刷新活动时间 |
| 6 | 发一条窄任务，例如“只使用 `vdp_*`，先 `vdp_status`，再列出授权目录” | 工具执行结果应来自子桌面；不要同时授权其他桌面/终端工具 |
| 7 | 需要手操时点「接管」或「暂停 AI」，或发 `/vdp pause` | 后续队列停止派发；**已提交的操作可能尚未完成**，先检查真实窗口和文件 |
| 8 | 结束时保存文件，从**子桌面**开始菜单注销该子桌面 | 子会话退出；只关预览窗仅断开连接，不等于注销 |

`vdp_folder`、`vdp_read`、`vdp_write`、`vdp_office` 的目录范围由配对根决定。要让 AI 操作标准桌面窗口，先在子桌面打开对应资源管理器/Office 窗口，再由用户在“授权窗口”流程确认；`vdp_press` 每次仍要人工确认。自绘或受保护控件请手动接管。

## 4. 故障排查

| 现象 | 检查与处理 |
| --- | --- |
| `/vdp` 后没有预览窗 | 确认插件已启用且是 `dsh-virtual-desktop-pro`；核对 DSH 为 0.3.x；单独运行 `node pro/build.js --verify` 查看原生编译问题；查看 DSH 插件日志。用新会话重试 `/vdp` |
| 编译失败 | 确认是 64 位 Windows、Node ≥20.18，`%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe` 存在。源码路径、Antivirus 对刚生成 exe 的拦截也可能造成错误，请读原始报错并核对下载来源；不要从不明网站补一个 exe |
| 点击连接报策略/能力不足 | 说明当前 Windows 环境未提供可用子会话能力。停止试用，按原方式手动工作；本插件不修改系统策略、不绕过拒绝 |
| 提示已有子桌面 | 先在另一子桌面保存工作并手动注销/重启，再让用户点击连接；不要在未知会话里强行结束进程 |
| 工作面板找不到、配对超时或拒绝 | 确认在**子桌面**通过“工作面板路径”启动的是同一份程序、同一用户；确认选的是本地固定磁盘上的普通非根目录，排除网络路径、目录链接/重解析点和保留设备路径 |
| 模型说未连接、未配对或没有权限 | 状态依次需要：用户连接 → 子桌面工作面板配对 → 预览窗「交给 AI」。模型不能自行完成其中任何一步；重新用 `/vdp status` 核对当前对话 |
| 窗口控件列不出或无法按 | 只支持资源管理器和标准 Office 16 主窗口中的具名可见控件；最多 80 个，标识刷新会变。第三方应用、自绘/受保护 UI 及复杂弹窗请直接手动接管 |
| 工具超时或你刚点了接管 | 到子桌面/目录检查是否已写出部分结果。超时不等于操作回滚；不要立即让模型重复“新建”，先读回或改名另存 |
| 新建 DOCX/XLSX/PPTX 失败 | 在**子桌面**确认对应桌面 Office 已安装、已激活，能够正常手动新建保存；先在子桌面打开并授权应用窗口。读取文档文字不依赖此步。Office GUI 自动化仍是公开 Beta 的待验收项 |
| 主屏受到意外影响 | 立即点「接管」或发 `/vdp pause`，保存后从子桌面注销。记录 Windows/DSH/Office 版本、显示器与 DPI 配置，作为兼容性报告；不要继续把未验收行为当安全隔离使用 |

如果问题涉及权限绕过、提示注入、越权文件访问或凭据泄露，请按[安全策略](../SECURITY.md)私下报告。

## 5. 停用、卸载与清理

1. 先停止任务，确认没有待派发的目录/窗口操作；在子桌面保存文件。
2. 从子桌面开始菜单注销该子桌面。只关闭预览窗只是断开连接，不会注销 Windows 子会话。
3. 在 DSH 插件页停用或移除 `dsh-virtual-desktop-pro`；或在测试 profile 中使用对应插件管理器的移除操作。移除后新会话不再有 `/vdp` 和 `vdp_*`。
4. 可选：若是在自己的源码副本中试用并想清理编译产物，关闭相关进程后可删除被忽略的 `pro/bin/`。这只清理由本地编译的辅助程序；你的文档和测试目录不会被插件卸载程序删除，请自行检查。

本插件不自动启动其他程序，也不写登录自启动项；不要用第三方的“系统清理”替代上述正常卸载流程。

## 6. English quick install

Requirements: Windows 11 x64, DSH Desktop 0.3.x, Node.js ≥20.18, and the Windows-bundled .NET Framework x64 C# compiler. From a trusted checkout or Release source archive, run `npm test` then `npm run check`. The new build is not published on npm and was not installed into the maintainer's acting DSH profile during release preparation. Install the unpacked folder (or release `.tgz`) as a local DSH 0.3.x bundle through the Plugins page or the host's `plugin_manager`, enable **`dsh-virtual-desktop-pro`**, then open `/vdp` in a new conversation. Follow the eight first-run checks above, beginning with a disposable folder. Report reproducible issues with version and logs, never private documents or credentials.
