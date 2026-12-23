# 更新日志

本项目的用户可见变化、验证范围与新已知边界记录在此。格式参考 Keep a Changelog；版本以 [GitHub Releases](https://github.com/luhongjun33-blip/dsh-windows-desktop/releases) 与 `package.json` 为准。

## [未发布]

暂无条目。真实子桌面登录与桌面 Office 自动化的实机验收结果会在完成后补入。

## [0.2.0-beta.1] - 2026-12-23

首个公开 Beta 源码发布。包名 `dsh-virtual-desktop-pro`（仓库名 `dsh-windows-desktop`），面向 Windows 11 x64 与 DSH Desktop 0.3.x，`engines.dsh: >=0.3.0-rc.1 <0.4.0-0`。本次只发布源码、文档、素材与测试，不上 npm、不附带构建后的 `DesktopPro.exe`。

### 新增

- 独立的 DSH 本地子桌面插件入口：`/vdp` 预览、`/vdp status`、`/vdp pause`。
- 七个窄能力工具：`vdp_status`、`vdp_folder`、`vdp_read`、`vdp_write`、`vdp_office`、`vdp_controls`、`vdp_press`。
- 本机预览窗 ↔ 子桌面工作面板的 JSON 行桥、所有者/配对/限时授权与人工接管；任务串行并报告超时。
- 目录列举/探索/新建最后一级文件夹；文本与非宏 OOXML 文字读取；新建纯文本与通过桌面 Office COM 新建办公文档。
- 资源管理器/Office 16 标准窗口的具名 UIA 控件只读清单与需逐次确认的控件操作。
- 中英文 README；开发与安全说明、安装指南、兼容性表、演示脚本、验证记录、贡献与安全策略。
- 原创 Logo、Hero、概念界面预览与架构图（SVG 与对应 PNG）；界面图明确标注为非实机截图。
- 虚构演示工作区及四个只使用 `vdp_*` 的可复制示例任务。
- 仅依赖内置模块的 Node 契约测试、Markdown 本地链接与标题锚点检查、原生自检、可选真实格式 Office 读取样例脚本与隔离 Cordis 上下文测试；本地原生构建入口。

### 安全与边界

- 直接文件工具只在用户配对的本机固定磁盘普通项目目录内解析路径，拒绝已有目标覆盖、UNC/非固定盘/盘根、目录链接/重解析路径与保留设备名。
- 模型不能自行连接、选择目录或授予权限；约 10 分钟无任务会过期；接管后不再派发后续任务。
- 不提供普通远程主机入口、通用终端、任意截图或全局键鼠；不绕过系统策略。
- 公开 Beta 不是安全沙箱；已提交任务可能超时后完成，确认的 Office 菜单可能产生自身对话框或其他副作用。请阅读[开发与安全说明](docs/PRO.md)。

### 本次验证摘要

- 见[验证记录](docs/VERIFICATION.md)：Node 7 项自动测试、JS 语法、文档链接检查、原生编译与自检、探针读数、真实格式 DOCX/XLSX/PPTX 文字读取、隔离 Cordis 上下文测试。
- 已在 Windows 11 家庭中文版 26H2 x64（Build 26300）与 DSH 运行环境 `0.3.0-rc.4` 下核对。

### 已知未验收

- 未把新版安装进当前用户的 DSH `desktop` profile；真实 profile 安装、启用、`/vdp` 与卸载待做。
- 真实子桌面首次登录、注销/重开、系统策略拒绝与重定向设置待做。
- 桌面 Word/Excel/PowerPoint 真实创建、保存和读回，以及 UIA 窗口控制与接管竞态待做。
- 多显示器/DPI、主屏持续输入时主屏焦点/剪贴板/单实例应用行为待做。

[未发布]: https://github.com/luhongjun33-blip/dsh-windows-desktop/compare/v0.2.0-beta.1...main
[0.2.0-beta.1]: https://github.com/luhongjun33-blip/dsh-windows-desktop/releases/tag/v0.2.0-beta.1
