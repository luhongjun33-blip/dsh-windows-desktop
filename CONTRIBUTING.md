# 贡献指南

[返回 README](README.md) · [开发与安全说明](docs/PRO.md) · [验证记录](docs/VERIFICATION.md) · [安装指南](docs/INSTALL.md)

感谢你愿意改进 DSH Windows Desktop。当前是公开 Beta，最有价值的贡献是**可复现、脱敏的兼容性记录**和小而清晰的边界修复。

## 开始之前

- 先搜索已有 issue；新问题请写清 DSH 版本、插件版本、Windows 构建/SKU、Office 版本、复现步骤、期望与实际结果。
- 附上脱敏的日志、`node pro/build.js --probe` 输出（如方便）和最小测试文件。不要上传真实客户资料、账号、token、私人桌面截图或未清理的 Office 最近文件列表。
- 安全漏洞不要开公开 issue，按 [SECURITY.md](SECURITY.md) 私下报告。
- 功能建议请明确是否符合项目的“窄能力、用户逐次授权、本地子桌面”方向。新增通用终端、全局键鼠、任意截图、远程主机入口或自动绕过确认，不属于本项目的路线。

## 本地开发

```powershell
git clone https://github.com/luhongjun33-blip/dsh-windows-desktop.git
Set-Location dsh-windows-desktop
npm test
npm run check
```

没有 npm 时可直接用 Node 运行 [pro/build.js](pro/build.js) 和 `node --test test/desktop.test.js`。需要 Node.js ≥20.18、64 位 Windows 11 与 Windows 自带 .NET Framework C# 编译器。运行与构建不需要新增第三方 npm 依赖；请避免为小改动引入依赖或把编译好的 exe 提交进仓库。

开发和测试时：

- 用虚构/一次性目录。Office GUI 自动化、真实子桌面登录和主屏焦点测试不在 CI 中运行，必须由人在测试桌面完成并记录版本。
- 不要把真实 DSH `desktop` profile 当作开发目录，不要覆盖其 `node_modules`。集成测试使用 `test/cordis.mjs` 的隔离上下文；安装验收用干净测试 profile。
- 仓库不跟踪 `pro/bin/`、日志、录屏原素材、token、`.env`、签名证书或个人绝对路径。
- 原始 Office 样例由可选 `test/office-fixtures.py` 生成；需要事先安装 `python-docx`、`openpyxl`、`python-pptx`，它不启动 Office。

## 修改契约

1. 保持“七工具、显式授权”面窄。修改工具名、参数或授权状态机时，同时更新中文 [PRO.md](docs/PRO.md)、英文 [PRO.en.md](docs/PRO.en.md)、中英文 README 与测试。
2. 新的用户可见能力必须经过预览窗/工作面板的用户动作；模型不能自己连接、配对、授权、解限目录或刷新自身权限。
3. 任务仍串行、可超时、可撤销后续派发；任何超时不能静默自动重试创建。不要通过杀死用户的 Office/Explorer 进程来“撤销”。
4. 直接文件路径继续限制在用户授权根内，拒绝越界和重解析链接。不要把 Office 菜单的副作用描述成受同样强的沙箱约束。
5. UI 自动化继续限定在明确支持的主窗口与有名称可见控件；新增应用支持应有真实 UIA 证据，而非仅靠控件名猜测。
6. `package.json` 保持 `private: true`，发布仅含源码/文档/测试。构建及运行均不新增不必要的联网或遥测。
7. 文档必须区分“测试通过”“探针读到”“待实机验收”。概念图始终标明是示意图；无实机截图时不伪造运行记录。

## 提交与 Pull Request

- 建议一个 PR 只解决一件事；标题用简短的中文或英文祈使句即可。不要在 PR 中提交生成物或无关格式化改动。
- 说明动机、具体改动、实际运行的命令及结果，以及仍未验证的内容。UI/交互变化附脱敏后的真实截图或测试记录（概念图不算实机证据）。
- 提交前至少运行 `npm test` 与 `npm run check`；涉及 Office 样例读取时运行 `python test/office-fixtures.py`；涉及 DSH 集成时在说明中写清是否运行 `test/cordis.mjs --window` 与真实 profile 验收情况。
- 维护者可能要求减少能力面、补充失败路径或把文档的强表述改回证据支持的范围；这是 Beta 阶段的正常审查。
- 提交即表示你确认有权按本仓库 [MIT 许可证](LICENSE) 贡献这些代码/文档。请保留原项目版权声明与许可证。

不保证每个建议都被合并，但带复现与边界的 issue 远比一句功能愿望更有帮助。感谢你把测试限制在虚构数据和可恢复环境中。
