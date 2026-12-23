# 验证记录

> 版本：`0.2.0-beta.1`（Beta） · 记录日期：2026-12-23（Asia/Shanghai）
> 原则：先写“实际观察到了什么”，再写“因此可以推出什么”。未运行的测试与未打开的窗口不写成已通过。

## 1. 证据分层

| 层级 | 含义 | 本版状态 |
| --- | --- | --- |
| 静态检查 | JavaScript 语法、工具契约、路径规则、文档链接 | 已执行 |
| 自动测试 | 无窗口的单元测试、Office 文档解析样例 | 已执行 |
| 原生自检 | 重新编译 `DesktopPro.exe`，运行内置 `--check` | 已执行，26 项通过 |
| 隔离宿主 | 在临时 Cordis 上下文加载插件，验证注册、权限门与卸载 | 已执行 |
| 能力探针 | Windows 会话、授权与原生依赖是否可用 | 已执行 |
| 人工端到端 | 真实用户连接、配对、授权，读/写/Office，真实 Office 窗口与文件回读 | **尚待实机验收** |

自动测试全部通过不等于手动链路已验收。

## 2. 环境

| 项目 | 实测值 |
| --- | --- |
| 系统 | Windows 11 家庭版，版本 26H2，OS 内部版本 26300 |
| 架构 | x64 |
| DSH | 0.3.0-rc.4（运行中的桌面宿主） |
| Node.js | v24.22.3（本次用于检查的运行时） |
| Python | 3.12.14（测试夹具使用） |
| PowerShell | 5.1（不是 PowerShell 7） |
| Office | 本机可探测到原生依赖，但本次**没有**通过真实的 Word、Excel、PowerPoint 自动化保存做验收 |

Beta 的目标平台是 Windows 11 x64。其他 Windows 版本、ARM64、Windows Server、WPS、虚拟桌面或远程桌面会话均未验证。

## 3. 自动命令与实测输出

以下命令在仓库根目录执行。可使用安装了 Node.js 20.18+ 的普通终端；本机没有可用的 `npm` 命令，因此直接调用 Node 可执行文件运行同一组脚本。

```powershell
node --check pro/index.js
node --check pro/bridge.js
node --check pro/build.js
node --test test/desktop.test.js
node test/docs-links.mjs
node pro/build.js --verify
python test/office-fixtures.py
```

等价于 `npm run check` / `npm test` 所覆盖的检查（`npm run check` 现在还包含文档链接检查与原生自检）。

| 检查 | 结果 |
| --- | --- |
| 三个 JavaScript 入口语法检查 | 全部 exit 0 |
| `test/desktop.test.js` | **7 个测试，7 通过，0 失败**，约 81 ms |
| `test/docs-links.mjs` | 17 个 Markdown 文件中的 120 个本地目标全部存在，4 个标题锚点全部命中 |
| `node pro/build.js --verify` | exit 0；输出 `Built DesktopPro.exe` 与下方自检 JSON |
| `python test/office-fixtures.py` | exit 0；输出 `PASS docx, xlsx, pptx` |

原生自检 JSON：

```json
{"passed":26,"liveOffice":false,"connected":false}
```

`passed:26` 是原生辅助程序内置检查的计数；`liveOffice:false` 与 `connected:false` 是如实态标志，表示这次自检没有操作真实 Office，也没有连接到已经人工授权的工作窗口。

### 3.1 单元测试覆盖

`test/desktop.test.js` 的 7 个测试：

1. 手动启动、单一所有者，模型操作本身不会打开窗口。
2. 只暴露明确声明的能力，未注入旧辅助工具或宿主内部入口。
3. 相对路径保持在用户选择的目录内。
4. 直接写入仅允许纯文本文档。
5. 已中止的调用不会被投递。
6. DSH 清单不包含旧辅助脚本与宿主二进制。
7. 源码分发时在本机按需构建原生辅助程序。

这些测试使用 Node 内置测试运行器，无需安装第三方依赖。

### 3.2 Office 样例说明

`test/office-fixtures.py` 仅检查文档读取侧的格式样例：生成并校验 `.docx`、`.xlsx`、`.pptx` 素材，供读取路径使用。它验证的是包结构和解析前提，**不是** COM（Word/Excel/PowerPoint 自动化）写入端到端通过。真实的新建并另存、文件能否被 Office 正常打开、是否会弹出受保护视图或信任提示，仍需人工验收。

## 4. 隔离 Cordis 上下文

使用 DSH 自带的 Electron Node 运行 `test/cordis.mjs --window`，并让 `DSH_ASAR` 指向当前安装的 `app.asar`。测试在独立 Cordis 上下文中进行，不写入当前 profile，也不安装插件到当前桌面环境。

实测 stdout：

```text
registered vdp vdp_controls vdp_press vdp_status vdp_folder vdp_read vdp_write vdp_office
unconnected controls denied
disposed
```

exit 0。它证明：注册了预期的七个 `vdp_*` 工具；未建立人工连接时 `vdp_controls` 被拒绝；插件卸载后窗口与注册被清理。它**不**证明真实用户界面已配对或已授权当前会话。

## 5. 本机能力探针

在开发机运行：

```powershell
node pro/build.js --probe
```

此前实测输出：

```json
{"activex":true,"childOnly":true,"enabled":true,"existingChild":false,"connected":false}
```

这些标志描述本机当前的原生依赖与会话探测结果；`connected:false` 是预期状态，因为探针不代替用户发起连接。

## 仍需实机验收的项目

在宣称“生产可用”之前，需要一位真实用户在 Windows 桌面会话中逐项完成并留存证据（命令输出、结果或脱敏截图）：

- [ ] 从干净的本地解压目录或 `.tgz` 经 DSH 安装，插件能正常加载，无残留旧工具注册。
- [ ] 真实点击「连接本机」并核对 Windows 界面登录、仅当前用户可访问的命名管道和进程路径。
- [ ] 在 Windows 子桌面手动选定文件夹并完成配对；拒绝盘符根目录、父目录、链接/重解析点、不存在的目录。
- [ ] 点击「交给 AI」后工具可用；点击「接管」或 `/vdp pause` 后模型调用被拒或中止；暂停后不自动重试。
- [ ] 用 `vdp_folder list` / `mkdir` 读取与创建一个新文件夹，用 `vdp_read` 读真实文本，用 `vdp_write` 新建 `.txt` 与 `.md` 并读回；覆盖已有文件、路径穿越、链接、保留设备名均被拒。
- [ ] 用 `vdp_office` 分别在真实 Microsoft Word、Excel、PowerPoint 新建并保存 `.docx`、`.xlsx`、`.pptx`，人工在子桌面检查窗口与文件，再读回内容。
- [ ] 用 `vdp_folder explore` 打开授权资源管理器，`vdp_controls` 只返回用户单独选定的窗口控件，`vdp_press` 每次都要求人工确认；取消或拒绝不会触发动作。
- [ ] 授权过期、宿主退出、子窗口关闭、任务超过宽限时间时，工具返回明确错误，主屏不接收回退操作。
- [ ] 检查子桌面内容只出现在用户可见的新桌面，不遮挡、不控制主屏；断开后不残留后台窗口或未释放的 COM 进程。
- [ ] 在 GitHub Actions 实际运行 Windows 20.x/24.x 矩阵并通过；真实 Office 端到端不属于无头 CI 的替代品。

未完成以上验收前，请按 Beta 的定位使用：先在虚拟机的可丢失副本或独立演示目录中试用，保留可供人工恢复的原文件。

## 未包含在本轮验证的事

- 真实 Microsoft Office GUI 自动化新建与保存。
- 真实 Explorer 控件读取及 `vdp_press` 逐次确认。
- 已安装到当前 DSH profile 后的升级/卸载。
- GitHub 上的实际 CI 运行（见仓库 Actions 页面；首次推送后由工作流执行）。
- 任何云端、远程桌面、多人共用或跨对话授权场景。
