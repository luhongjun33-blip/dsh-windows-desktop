# 兼容性说明

[返回 README](../README.md) · [安装指南](INSTALL.md) · [验证记录](VERIFICATION.md) · [English README](../README.en.md)

本页区分**已验证的证据**、**仅从探针读到的状态**与**仍需实机验收的行为**。`v0.2.0-beta.1` 是公开 Beta；未列出的组合不应默认可用。

## 版本与清单

| 项目 | 版本/要求 | 本次发布准备的证据 |
| --- | --- | --- |
| 插件包 | `dsh-virtual-desktop-pro@0.2.0-beta.1`；`private: true` | 清单、测试与发布包内容检查 |
| 插件引擎 | `engines.dsh: >=0.3.0-rc.1 <0.4.0-0` | 对照开发环境实际运行的 DSH 版本与隔离 Cordis 上下文 |
| DSH Desktop | 0.3.x；开发核对运行时 `0.3.0-rc.4` | 按你的要求没有把新版安装进当前 `desktop` profile，因此未做真实安装验收 |
| Node.js | `>=20.18` | 在 Node 24.x（本机实测 v24.22.3）运行检查 |
| 操作系统 | Windows 11 x64 | 编译、原生自检、探针；完整登录验收待做 |
| 原生编译器 | Windows 自带 .NET Framework 4.x x64 C# 编译器 | 从 `pro/native/*.cs` 成功构建 `DesktopPro.exe` |
| npm 依赖 | 运行与构建无第三方 npm 依赖 | `package.json` 未声明外部依赖；测试只使用 Node 内置模块 |
| Office 样例脚本（可选） | Python + `python-docx`、`openpyxl`、`python-pptx` | 仅用于生成/读取真实格式样例，不是插件运行依赖，也不启动 Office |

> 本仓库的 `package.json` 设为私有是为了避免误发布到 npm；它不是“源码不公开”。源码以 MIT 许可公开在 GitHub。

## 开发机探针读数

环境为 **Windows 11 家庭中文版 26H2，Build 26300，x64**。运行 `node pro/build.js --probe` 后：

```json
{"activex":true,"childOnly":true,"enabled":true,"existingChild":false,"connected":false}
```

| 字段 | 本次读到的值 | 含义 |
| --- | --- | --- |
| `activex` | `true` | 本机可创建 ActiveX 子会话客户端对象并读到 `ConnectToChildSession` 配置 |
| `childOnly` | `true` | 客户端按本机/子会话模式初始化后读到的模式值 |
| `enabled` | `true` | 当前环境读回的子会话开关为启用 |
| `existingChild` | `false` | 探测时没有已存在的子会话；不保证以后没有 |
| `connected` | `false` | **预期值**：探针只读状态，没有登录也没有发起连接 |

这个结果只说明“控件与开关可读”。它**不等于**登录成功，不能证明真实会话能创建、重定向设置按预期生效、主屏不被影响，或 Office GUI 自动化已经可靠。Windows 版本、系统策略、会话占用和 DSH 版本都可能改变实际行为。

## 支持矩阵

| 环境/能力 | 状态 | 说明 |
| --- | --- | --- |
| Windows 11 x64（开发机 26H2 家庭中文版） | 构建与探针已通过；实机流程待验收 | 这是当前首要目标环境。家庭版能否在实际策略下完整登录须实测，不以探针代替 |
| Windows 11 其他 SKU/版本 | 未逐一验证 | 受同样的 Windows 子会话与 Office 条件影响；欢迎带版本与探针结果反馈 |
| Windows 10 x64 | 未验证 | 不宣称可用；清单面向 Windows 11 目标 |
| Windows ARM64 | 不支持 | `package.json` 声明 x64 |
| Windows Server、Linux、macOS | 不支持 | 依赖 Windows 桌面会话、命名管道、UIA 与 Windows 原生 C# 工具链 |
| 中文 Windows 界面 | 开发环境默认语言；原生自检覆盖部分中文消息 | 预览/面板/错误字符串为中文；其他界面语言仍可操作完整子桌面，未做完整无障碍/本地化验收 |
| DSH Desktop 0.3.x | 清单与隔离上下文已核对；实际 profile 安装待验收 | 仅声明在 `>=0.3.0-rc.1 <0.4.0-0`。0.4+ 和其他前端不在此包承诺内 |
| Node.js 20.18+ / 24.x | 测试在当前 24.x 通过；下限来自引擎声明 | 未声称在每个 20.x 补丁版本跑过；建议用 DSH 自带运行时或受支持 LTS |
| 文本文件读取 | 已测试 | UTF-8 建议；其他编码/复杂 CSV 解析未保证 |
| DOCX/XLSX/PPTX 文本提取 | 真实格式样例已测试 | 仅处理非宏 OOXML 文字，不启动 Office；公式/宏不执行；不返回完整排版、图片、批注等 |
| 新建 TXT/Markdown | Node 与原生契约测试已覆盖 | 不覆盖已有文件；磁盘满/权限/杀软锁文件等系统失败需据实报告 |
| 新建 DOCX/XLSX/PPTX | **尚未实机验收** | 通过子桌面中已安装的桌面版 Microsoft Office COM 自动化；需用户在子桌面启动并授权应用窗口 |
| 资源管理器/Office 16 标准窗口控制 | 代码路径存在；真实 UIA 全流程 **尚未实机验收** | 仅具名可见按钮/菜单/标签页；≤80；标识每次会变；逐次人工确认 |
| WPS、LibreOffice、自定义办公软件 | 不在支持范围 | 不保证目录识别、控件名、COM 创建或语言兼容 |
| 多显示器、不同 DPI、触摸、输入法、安全桌面 | 未验收 | 可能影响预览定位、焦点、UIA 和确认弹窗；请报告具体配置 |
| 主屏持续输入时保持无干扰 | **待实机验收** | 设计上仅面向子桌面窗口，但焦点、剪贴板、单实例应用需要真实验证 |

## 功能边界不随 Windows 版本放宽

- 不提供远程主机访问、任意键鼠注入、系统快捷键、通用截图或终端。
- 不绕过 Windows 策略；策略拒绝或已有其他子桌面时停止并由用户处理。
- 不保证强安全隔离：同一 Windows 用户/磁盘；恶意文档、恶意程序或额外授予的通用工具不在此保护范围。
- 不保证所有第三方自绘/受保护控件可读；无法访问时由用户在完整子桌面中手动处理。
- 不修订系统开关、不注册自启动、不自动重连；重试可能造成重复创建，超时后先读回或人工检查。

## 报告兼容性问题

请在 issue 中附上：DSH 版本、插件版本、Windows `winver`（版本/Family/SKU）、是否多显示器及 DPI、Office 产品与版本、复现步骤、`node pro/build.js --probe` 返回（如方便）、脱敏后的错误消息。**不要附带账号密码、私人文档、未脱敏的目录列表或 tokens。** 安全问题按[安全策略](../SECURITY.md)处理。
