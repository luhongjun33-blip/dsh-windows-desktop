# DSH Windows Desktop

[English](README.en.md) · [安装指南](docs/INSTALL.md) · [兼容性](docs/COMPATIBILITY.md) · [演示脚本](docs/DEMO.md) · [验证记录](docs/VERIFICATION.md)

![DSH Windows Desktop：给 DSH 一个独立的 Windows 本地子桌面](assets/hero.png)

**给 DeepSeek Harness（DSH）一个独立的 Windows 本地子桌面。** AI 在你选定的文件夹里整理资料、读取文档、新建 Office 文件；你在独立预览窗里看见子桌面，随时接管。主屏继续做你的事。

`公开 Beta` · `v0.2.0-beta.1` · `Windows 11 x64` · `DSH Desktop 0.3.x` · `MIT`

> [!IMPORTANT]
> **这是 Beta，不是已完成实机验收的正式版。** 原生编译、探针、文件读取和自动化检查已通过；真实子桌面登录、主屏交互隔离、桌面版 Office 自动化仍需实机验收。请先阅读[兼容性](#兼容性)与[仍需实机验收的项目](docs/VERIFICATION.md#仍需实机验收的项目)。

---

## 界面预览

![DSH Windows Desktop 概念界面：预览窗、子桌面工作面板与授权提示](assets/preview.png)

*原创概念绘制，展示布局与界面文案，**不是运行截图**。真实外观取决于 Windows 版本、DPI 与 DSH 版本。*

## 为什么做这个插件

普通桌面自动化往往直接操作你正在使用的主屏：窗口抢焦点、输入被打断、权限边界也不直观。DSH Windows Desktop 把工作区放进 **Windows 自己的本地子会话**，并把“谁能做什么”拆成几次明确的用户决定。

- **独立空间**：预览窗和子桌面与主屏分开；文件工作发生在子桌面。
- **看得见**：你可以旁观，也可以直接操作完整子桌面；模型收到的是结构化结果，不是任意截屏。
- **收得住**：模型不能自行连接、选择目录或授予权限；点击「接管」后不再派发后续任务。
- **能力窄而清楚**：只暴露 7 个 `vdp_*` 工具，没有通用终端、全局键鼠或任意程序启动接口。
- **本地第一**：预览与控制链路只在本机；不提供普通远程主机入口。

## 它能做什么

| 场景 | 用户可见的结果 | 边界 |
| --- | --- | --- |
| 整理工作目录 | 列出、探索选定目录，新建最后一级文件夹 | `vdp_folder`；枚举最多 200 项 |
| 读取资料 | 读取 TXT / MD / CSV / TSV 与 DOCX / XLSX / PPTX 的文字 | 最多 20 MB；返回最多 16000 字符；不保留排版、图片等所有格式 |
| 写纯文本文件 | 新建 TXT 或 Markdown | 已有路径被拒绝 |
| 创建办公文档 | 通过子桌面中已安装的桌面版 Office 新建 DOCX / XLSX / PPTX | 需用户先在子桌面启动并授权相关窗口；真实 Office 自动化尚未实机验收 |
| 查看并操作标准窗口 | 读取资源管理器 / Office 16 授权窗口内的按钮、菜单、标签页，并在人工确认后触发一次操作 | 仅 UI Automation 具名可见控件；最多 80 个；自绘、受保护弹窗需手动接管 |

**明确不在能力清单内**：删除、移动、重命名或覆盖已有文件；任意截图；系统快捷键；通用键鼠注入；终端命令；启动任意程序；远程桌面连接。WPS、第三方办公软件和非标准控件不在当前范围内。

## 工作方式

![工作方式：主桌面 DSH、本机命名管道、Windows 子桌面与四步授权](assets/architecture.png)

1. **主桌面 · DSH**：`/vdp` 打开独立预览窗，不授予权限。工具网关把当前对话的 `vdp_*` 调用交给预览窗；模型不能自行打开窗口或授予权限。
2. **本机命名管道**：只允许当前 Windows 用户访问，核对进程、子会话编号与程序路径；使用 JSON 行协议和 `WORKSPACE/1` 握手。任务串行执行，超时后要求人工核查，避免重复写入。
3. **Windows 子桌面**：你在 Windows 自己的登录界面登录；再在子桌面启动同一份 `DesktopPro.exe` 作为工作面板，手动选定工作目录。工作面板、预览窗和 DSH 对话三方对得上，才建立配对。
4. **授给 AI**：你点击「交给 AI」，当前 DSH 对话才能执行目录与文档操作。界面控件操作另有逐次确认，不会因为给了目录权限就自动放行。

更完整的设计、消息与撤销逻辑见[开发与安全说明](docs/PRO.md)。

## 快速开始

### 环境要求

- Windows 11 x64（当前开发与验证环境为 Windows 11 家庭中文版 26H2，Build 26300）。
- DSH Desktop 0.3.x（`engines.dsh` 为 `>=0.3.0-rc.1 <0.4.0-0`；开发核对的运行时为 `0.3.0-rc.4`）。
- Node.js ≥ 20.18；运行测试还需要 npm 或直接调用 Node。
- 构建原生辅助程序使用 Windows 自带的 .NET Framework 4.x x64 C# 编译器；**没有第三方 npm 依赖**。
- 若使用新建 Office 文档或窗口协作：子桌面内已安装并授权的桌面版 Microsoft Word、Excel、PowerPoint 及 Windows 资源管理器。

### 从源码准备

```powershell
git clone https://github.com/luhongjun33-blip/dsh-windows-desktop.git
Set-Location dsh-windows-desktop
npm test
npm run check
```

仓库**不提交可执行文件**。首次运行检查或 `/vdp` 时，会从 [原生源码](pro/native) 编译到被忽略的 `pro/bin/DesktopPro.exe`。发布包只包含源码、文档和测试。

### 安装进 DSH

本项目目前不发布到 npm。把解出的仓库目录（或 Release 中的源码包 `.tgz`）作为 DSH 0.3.x 的本地组合包安装，然后在插件页启用 **`dsh-virtual-desktop-pro`**。在 DSH Desktop 中从**插件页 → 安装组合包**选择本地目录即可；其他 profile 或高级命令行方式见[安装指南](docs/INSTALL.md)。

> 本次发布准备**没有把新版本安装进维护者当前使用的 DSH profile**。安装入口以你所用 DSH 版本的插件页为准；安装教程来自 DSH 0.3.x 的插件机制说明。

### 第一次使用

1. 新建或打开一个 DSH 对话，输入 `/vdp`。应出现**独立的本机预览窗口**，此时还没有授权。
2. 在预览窗点击「连接本机」，由你在 Windows 登录界面完成登录。Windows 系统策略拒绝或已有其他子桌面时，程序停止接入，不改系统设置。
3. 登录后点击「工作面板路径」，按提示在**子桌面**的资源管理器地址栏打开同一份 `DesktopPro.exe`，进入 **DSH · 子桌面工作面板**。
4. 在工作面板点击「选择文件夹并配对」，选择一个普通项目目录；回到预览窗，状态应变为手动控制。
5. 点击「交给 AI」。当前对话获得约 10 分钟无任务的授权窗口，之后需要你再次授权。
6. 在对话中明确要求：**“只使用 `vdp_*` 工具，先调用 `vdp_status`。”** 可从[示例任务](examples/README.md)开始。
7. 需要人工处理时，点击预览窗「接管」、在授权状态点击「暂停 AI」，或发送 `/vdp pause`。工作面板的「解除配对」会停止接收目录任务。**已提交的文件操作可能仍会完成**，请先检查再继续。
8. 结束时先保存文件，再在**子桌面**的开始菜单注销该子桌面。只关闭预览窗是断开连接，不会注销登录会话。

更细的故障排查与卸载说明见[安装指南](docs/INSTALL.md)。

## 工具一览

| 工具 | 用途 | 关键限制 |
| --- | --- | --- |
| `vdp_status` | 查看连接、配对、忙闲与控制权 | 未连接时也可查询，返回未连接状态 |
| `vdp_folder` | `action`: `list` / `mkdir` / `explore`；`path` 为相对授权目录的路径 | 根目录由用户选定；`mkdir` 只建最后一级；枚举上限 200 |
| `vdp_read` | 读取 `path` 指向的文本或非宏 Office 文档 | 仅 TXT / MD / CSV / TSV / DOCX / XLSX / PPTX；≤20 MB、≤16000 字符；不执行宏或公式 |
| `vdp_write` | `path` + `text` 新建 TXT / Markdown | 不覆盖已有路径；总文本上限 60000 字符 |
| `vdp_office` | `path` + `text` 新建 DOCX / XLSX / PPTX | 调用已安装的桌面 Office；Excel 文本 TSV ≤500 行 × 52 列；PPT 用 `---` 分页、≤25 页；总上限 60000 字符 |
| `vdp_controls` | 读取用户授权窗口的按钮、菜单、标签页名称 | 仅资源管理器与标准 Office 16 主窗口；≤80 个具名可见控件；标识每次刷新会变 |
| `vdp_press` | 用上次读取的 `control` 标识请求一次操作 | 每次都要人工确认，并由主面板复核授权仍有效 |

`/vdp status` 与 `/vdp pause` 是对话内的命令；模型不能自行授予权限。工具返回的文件内容、控件名称会进入当前对话并可能发送给模型服务，请不要共享密钥、客户隐私或受保护资料。

## 安全与限定

- **子桌面不是安全沙箱。** 它和主桌面使用同一 Windows 账户与磁盘，写入会落到真实文件。这里的边界是“用户逐次授权的能力范围”，不是恶意软件隔离或强安全边界。
- **目录限制只约束直接文件操作。** 你另行确认的 Office 菜单或按钮可能打开应用自己的对话框、文件选择器，产生其他副作用；确认前请看清目标。
- **外部内容都可能带提示注入。** 文档、文件名、控件名称都是不可信数据；不要让它们扩大允许的目录或工具范围。任务中明确“只用 `vdp_*`”，且不要同时允许通用终端代替执行。
- **超时或接管后先核查。** 任务可能已写出部分结果；不要自动重试同一创建操作，先读取或手动查看。
- **只运行你理解的源码。** 插件会编译并运行本地原生辅助程序；发布前请核对 Release 校验和，详见[安全说明](SECURITY.md)。

## 兼容性

| 项目 | 状态 |
| --- | --- |
| Windows 11 x64 家庭中文版 26H2 | 开发机编译通过；原生探针返回 `activex=true, childOnly=true, enabled=true, existingChild=false, connected=false` |
| Windows 子会话 | 探针能读到本地子会话控件与开关；**真实登录成功、注销、重开与策略拒绝仍待实机验收** |
| DSH Desktop 0.3.x | 清单与引擎范围已核对（开发时运行时 `0.3.0-rc.4`）；没有把新版装入当前 profile 做界面验收 |
| 文本 / Office 文字读取 | Node 测试与原生自检通过；真实格式 DOCX / XLSX / PPTX 样例读取通过 |
| 创建 Word / Excel / PowerPoint | 代码路径存在，依赖子桌面中的桌面版 Office；**真实 Office 自动化尚未实机验收** |
| 主屏不被打扰 | 设计上仅操作子桌面窗口；**多显示器/持续主屏输入下的焦点、剪贴板和单实例应用行为仍待实机验收** |
| Windows 10、ARM64、Server、WPS、第三方办公软件 | 当前不支持或未验证 |

详细条件、探针输出含义与验收清单见[兼容性说明](docs/COMPATIBILITY.md)和[验证记录](docs/VERIFICATION.md)。

## 本地验证

```powershell
# Node 单元测试：7 项
npm test

# 全部基线：JS 语法、7 项测试、文档链接、原生构建与原生自检
npm run check

# 仅探测本机是否读到子会话控件与开关，不登录、不连接
node pro/build.js --probe

# 可选：需要 python-docx、openpyxl、python-pptx；不启动 Office
python test/office-fixtures.py
```

`--probe` 的 `connected=false` 是预期值。更多测试入口（含隔离 Cordis 上下文）见[验证记录](docs/VERIFICATION.md)。

## 项目结构

```text
dsh-windows-desktop/
├─ assets/                 原创 Logo、概念预览、架构图（SVG 与 PNG）
├─ docs/                   安装、开发、兼容性、演示与验证文档
├─ examples/               可直接复制的受控任务示例
├─ pro/
│  ├─ index.js             DSH 命令、7 个工具与所有者绑定
│  ├─ bridge.js            宿主—预览窗 JSON 行协议与超时/中止
│  ├─ build.js             本地 C# 编译器调用与自检入口
│  └─ native/              预览窗、工作面板、文件/Office/UIA 原生实现
├─ test/                   Node、原生、Office 样例与 Cordis 隔离测试
├─ cordis.patch.yml        DSH bundle 挂载声明
├─ package.json            包清单元数据（不发布 npm）
└─ CHANGELOG.md
```

## 参与、安全与许可

欢迎提交可复现的问题、兼容性记录与聚焦的改进。请先读[贡献指南](CONTRIBUTING.md)；安全问题按[安全策略](SECURITY.md)私下报告，不要在公开 issue 附带私人文档或凭据。

本项目是 [Jackson-118/dsh-virtual-desktop](https://github.com/Jackson-118/dsh-virtual-desktop) 的衍生改进，原版权声明保留在 [LICENSE](LICENSE)（MIT）。与 DeepSeek、Microsoft、豆包均无官方关联；Word、Excel、PowerPoint、Windows 等名称仅用于说明兼容对象。
