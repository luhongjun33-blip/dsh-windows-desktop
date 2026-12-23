# 示例任务

[返回 README](../README.md) · [演示脚本](../docs/DEMO.md) · [开发与安全说明](../docs/PRO.md)

这些提示词演示如何把任务收窄在 `vdp_*` 授权边界内。它们**不能**替你连接子桌面、配对目录或授予窗口操作权限；模型也不能自行完成这些用户动作。若 `vdp_status` 表明尚未准备好，模型应停下并告诉你下一步点哪里，而不要换用终端、脚本或另一套桌面工具。

## 开始前

1. 把 [demo-workspace](demo-workspace) 整个文件夹复制到临时目录，例如 `C:\Users\Public\Documents\dsh-vdp-demo`。里面全是虚构演示数据。
2. 在子桌面工作面板中配对这份**副本**所在目录；不要配对整个仓库，更不要配对真实工作盘。演示中的新建文件将写入该副本。
3. 在预览窗点「交给 AI」，然后从下面选择一个任务。

| 示例 | 目标 | 涉及工具 | 预期新文件 |
| --- | --- | --- | --- |
| [01-first-inspection.md](01-first-inspection.md) | 只观察：先确认状态，再查看目录和一份资料 | `vdp_status`、`vdp_folder`、`vdp_read` | 无 |
| [02-summary-new-file.md](02-summary-new-file.md) | 从两份输入提炼摘要，另存一份 Markdown | `vdp_status`、`vdp_folder`、`vdp_read`、`vdp_write` | `week-summary.md` |
| [03-office-report.md](03-office-report.md) | 把虚构费用清单做成新的 Excel 工作簿 | `vdp_status`、`vdp_read`、`vdp_office` | `expense-report.xlsx` |
| [04-ui-inspection.md](04-ui-inspection.md) | 只读查看用户授权资源管理器窗口的控件，不触发点击 | `vdp_status`、`vdp_controls` | 无 |

## 演示输入（全部虚构）

- [meeting-notes.md](demo-workspace/meeting-notes.md)：虚构项目周会纪要，含两个负责人、事项与一个待确认日期。
- [expenses.csv](demo-workspace/expenses.csv)：三笔虚构费用，合计 246 元，仅用于演示输入。

这些是**输入样例**，不是实际 AI 运行产物。真实运行后的新文件由插件写入你在子桌面授权的演示副本；预期输出与逐镜头说明见[演示脚本](../docs/DEMO.md)。
