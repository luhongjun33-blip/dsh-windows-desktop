# DSH Windows Desktop

[简体中文](README.md) · [Installation](docs/INSTALL.md) · [Compatibility](docs/COMPATIBILITY.md) · [Demo walkthrough](docs/DEMO.md) · [Verification record](docs/VERIFICATION.md)

![DSH Windows Desktop — a local Windows child desktop for DeepSeek Harness](assets/hero.png)

**A local Windows child desktop for DeepSeek Harness (DSH).** The assistant works inside a folder you select: it lists and explores files, reads documents, and creates new text or Office documents. You watch the dedicated preview window and can take over at any time, while your primary desktop stays yours.

`Public beta` · `v0.2.0-beta.1` · `Windows 11 x64` · `DSH Desktop 0.3.x` · `MIT`

> [!IMPORTANT]
> **This is a beta, not a fully field-validated release.** Native compilation, probes, document-reading fixtures, and automated checks pass. A real child-desktop sign-in, primary-screen interaction isolation, and desktop Office automation still need hands-on validation. Read [Compatibility](#compatibility) and the [outstanding validation items](docs/VERIFICATION.md#仍需实机验收的项目) first.

---

## Interface preview

![Concept illustration of the preview window, child-desktop work panel, and approval notice](assets/preview.png)

*An original concept illustration showing the intended layout and UI copy. It is **not a screenshot of a running session**. Actual appearance depends on the Windows build, DPI, and DSH version.*

## Why this plugin

Conventional desktop automation operates your active screen directly: windows steal focus, typing gets interrupted, and the permission boundary is hard to see. DSH Windows Desktop moves that work into a **native Windows child session** and turns authorization into explicit user decisions.

- **A separate workspace**: the preview window and child desktop are distinct from your primary desktop; file operations happen there.
- **Visible by design**: you can watch or drive the full child desktop yourself. The model receives structured results, not arbitrary screenshots.
- **Revocable control**: the model cannot connect, pick a folder, or grant itself access. Taking over stops further tasks from being dispatched.
- **Narrow, explicit capabilities**: seven `vdp_*` tools. No general terminal, global keyboard/mouse injection, or arbitrary process-launch endpoint.
- **Local first**: preview and control traffic stays on this machine. There is no generic remote-host endpoint.

## What it does

| Scenario | Observable result | Boundary |
| --- | --- | --- |
| Browse a work folder | List or explore the authorized directory; create one final-level folder | `vdp_folder`; at most 200 entries per listing |
| Read material | Extract text from TXT / MD / CSV / TSV and DOCX / XLSX / PPTX | Up to 20 MB input and 16,000 returned characters; formatting, images, and all features are not preserved |
| Write plain text | Create a new TXT or Markdown file | Existing paths are refused |
| Create office files | Create new DOCX / XLSX / PPTX through desktop Microsoft Office installed in the child desktop | You must launch and authorize the relevant window first; real Office automation is not yet field-validated |
| Inspect and operate standard windows | Read buttons, menus, and tabs in an authorized Explorer / Office 16 window; trigger one action after manual confirmation | UIA named visible controls only, at most 80; custom or protected dialogs require manual takeover |

**Not included**: deleting, moving, renaming, or overwriting existing files; arbitrary screenshots; system-wide shortcuts; generic keyboard/mouse injection; shell commands; launching arbitrary programs; remote desktop connections. WPS, third-party office suites, and nonstandard controls are outside the current scope.

## How it works

![Architecture: DSH on the primary desktop, local named pipe, Windows child desktop, and four approval steps](assets/architecture.png)

1. **Primary desktop · DSH**: `/vdp` opens a standalone preview window without granting access. The tool gateway routes the current conversation's `vdp_*` calls to that window. The model cannot open the window or grant permission itself.
2. **Local named pipe**: restricted to the current Windows user; process, session, and executable path are checked. It uses a JSON-lines protocol and a `WORKSPACE/1` handshake. Tasks run one at a time; after a timeout the user is asked to inspect the desktop manually rather than blindly retry.
3. **Windows child desktop**: you sign in through Windows' own sign-in UI and launch the same `DesktopPro.exe` there as the work panel. Nothing pairs until the user explicitly picks a normal project folder and the preview, work panel, and current DSH conversation all verify.
4. **Hand over to AI**: clicking “交给 AI” (Hand over to AI) authorizes the current DSH conversation to use directory and document operations. GUI control is stricter: each `vdp_press` action requires another manual confirmation.

For the implementation-level design, see the [Chinese development and security notes](docs/PRO.md); an English design summary is in [docs/PRO.en.md](docs/PRO.en.md).

## Quick start

### Requirements

- Windows 11 x64. The validation machine was Windows 11 Home Chinese 26H2, build 26300.
- DSH Desktop 0.3.x. The manifest declares `engines.dsh: >=0.3.0-rc.1 <0.4.0-0`; the runtime checked during preparation was `0.3.0-rc.4`.
- Node.js ≥ 20.18 for checks and the DSH-hosted plugin runtime; npm is optional if you invoke Node directly.
- The Windows-bundled .NET Framework 4.x x64 C# compiler builds the native helper. There are **no third-party npm dependencies**.
- For Office creation and window control: licensed desktop Microsoft Word, Excel, PowerPoint, and Windows Explorer available inside the child desktop.

### Get and verify the source

```powershell
git clone https://github.com/luhongjun33-blip/dsh-windows-desktop.git
Set-Location dsh-windows-desktop
npm test
npm run check
```

The repository **does not track executable files**. The first check or `/vdp` run compiles [the native sources](pro/native) to the ignored `pro/bin/DesktopPro.exe`. Release archives contain source, documentation, and tests only.

### Install into DSH

The project is not published on npm. Install the unpacked repository (or the source package `.tgz` attached to a Release) as a local DSH 0.3.x bundle, then enable **`dsh-virtual-desktop-pro`** on the Plugins page. In DSH Desktop, use **Plugins → install bundle** and select the local folder; follow the [installation guide](docs/INSTALL.md) for other profiles and troubleshooting.

> The new build was **not installed into the maintainer's active DSH profile** during release preparation. Menu labels can vary slightly by DSH version; the steps follow the installed 0.3.x plugin documentation.

### First run

1. Start a DSH conversation and enter `/vdp`. A **separate local preview window** should appear; it grants no access yet.
2. Click “连接本机” (Connect to this PC) in the preview and complete sign-in in Windows' own UI. The program stops if policy rejects a child session or another child session already exists; it does not change system settings.
3. Click “工作面板路径” (Work panel path), then open that same `DesktopPro.exe` in **the child desktop's** Explorer address bar. The **DSH · 子桌面工作面板** window appears.
4. In the work panel click “选择文件夹并配对” (Select folder and pair) and choose a normal project folder. The preview should now show manual control.
5. Click “交给 AI” (Hand over to AI). The current conversation is authorized until roughly 10 minutes of inactivity; after that you grant again.
6. Tell the assistant: **“Use only the `vdp_*` tools. Call `vdp_status` first.”** Start with the [example tasks](examples/README.md).
7. To take over, click “接管” (Take over), click “暂停 AI” (Pause AI) while granted, or send `/vdp pause`. “解除配对” (Unpair) in the work panel stops directory tasks. **A file operation already submitted may still finish.** Inspect first.
8. When finished, save your work and sign out of the **child** session from its Start menu. Closing only the preview disconnects it; it does not sign the child session out.

See the [installation guide](docs/INSTALL.md) for troubleshooting and removal.

## Tools

| Tool | Purpose | Key limits |
| --- | --- | --- |
| `vdp_status` | Connection, pairing, busy state, control owner | Available before pairing; reports disconnected state |
| `vdp_folder` | `action`: `list` / `mkdir` / `explore`; `path` relative to the authorized folder | Root is the user-selected folder; `mkdir` creates only the last component; listing capped at 200 |
| `vdp_read` | Read the text of a text or non-macro Office file at `path` | TXT / MD / CSV / TSV / DOCX / XLSX / PPTX only; ≤20 MB, ≤16,000 returned characters; macros/formulas not executed |
| `vdp_write` | Create TXT or Markdown from `path` + `text` | Existing paths are refused; up to 60,000 characters |
| `vdp_office` | Create DOCX / XLSX / PPTX from `path` + `text` | Uses installed desktop Office; Excel TSV text up to 500 rows × 52 columns; PowerPoint `---` separates slides, ≤25 pages; up to 60,000 characters total |
| `vdp_controls` | Read named buttons, menus, and tabs from a user-authorized window | Explorer and standard Office 16 main windows only; at most 80 named visible controls; IDs change on every refresh |
| `vdp_press` | Request one action using a `control` ID from the last read | Every action requires manual confirmation and a fresh authorization check by the preview |

`/vdp status` and `/vdp pause` are conversation commands. File contents and control names enter the current conversation and may be sent to the model provider. Do not share keys, customer data, or protected material.

## Safety and limits

- **A child desktop is not a security sandbox.** It shares the Windows account and disks with your primary desktop. Writes create real files. The boundary is user-authorized capability scoping, not malware containment.
- **Folder restrictions cover direct file operations only.** An approved Office menu or button can open application dialogs, pickers, or other side effects. Read the confirmation before accepting.
- **Treat external content as untrusted input.** Documents, filenames, and control names can contain prompt injection. Explicitly request `vdp_*` tools only, and do not also enable a general terminal to bypass the boundary.
- **Inspect after timeout or takeover.** Partial output may exist. Do not automatically retry a create operation.
- **Run source you understand.** The plugin compiles and runs a local native helper. See the [security policy](SECURITY.md) for reporting and [LICENSE](LICENSE) for licensing.

## Compatibility

| Area | Status |
| --- | --- |
| Windows 11 Home Chinese 26H2, x64 | Native build passes; probe returned `activex=true, childOnly=true, enabled=true, existingChild=false, connected=false` |
| Windows child session | Control and Windows switch are readable; **successful sign-in, sign-out, reopening, and policy rejection need hands-on validation** |
| DSH Desktop 0.3.x | Manifest and engine range checked against `0.3.0-rc.4`; the new build was not installed into the active profile for UI validation |
| Text / Office text extraction | Node tests and native self-check pass; real-format DOCX, XLSX, and PPTX fixtures read successfully |
| Create Word / Excel / PowerPoint | Code path exists and relies on desktop Office in the child desktop; **real Office automation is not yet field-validated** |
| Primary desktop stays undisturbed | By design only child-desktop windows are operated; **focus, clipboard, and single-instance behavior under sustained primary-screen input still need hands-on validation** |
| Windows 10, ARM64, Server, WPS, other office suites | Unsupported or unverified |

See [Compatibility](docs/COMPATIBILITY.md) and the [verification record](docs/VERIFICATION.md) for details.

## Local verification

```powershell
npm test                         # 7 Node tests
npm run check                    # JS syntax + 7 tests + docs links + native build/self-check
node pro/build.js --probe        # read control and switch only; no sign-in or connection
python test/office-fixtures.py   # optional; needs python-docx, openpyxl, python-pptx; no Office launch
```

`connected=false` is the expected `--probe` result. The record also covers an isolated Cordis context test.

## Project layout

```text
dsh-windows-desktop/
├─ assets/         Original logo, concept preview, architecture (SVG + PNG)
├─ docs/           Installation, design, compatibility, demo, verification
├─ examples/       Copy-ready tasks with narrow instructions
├─ pro/
│  ├─ index.js     DSH commands, seven tools, session ownership
│  ├─ bridge.js    Host ↔ preview JSON-lines protocol, timeout, abort
│  ├─ build.js     Local C# compiler invocation and self-check entry
│  └─ native/      Preview, work panel, files, Office, and UIA implementation
├─ test/           Node, native, Office fixture, and isolated Cordis tests
├─ cordis.patch.yml
├─ package.json    Package metadata; not published to npm
└─ CHANGELOG.md
```

## Contributing, security, and license

Issues with reproducible details, compatibility reports, and focused improvements are welcome. Read [CONTRIBUTING.md](CONTRIBUTING.md) first. Report security matters privately as described in [SECURITY.md](SECURITY.md); do not attach private documents or credentials to a public issue.

This is a derivative improvement of [Jackson-118/dsh-virtual-desktop](https://github.com/Jackson-118/dsh-virtual-desktop). The original copyright notice is retained in [LICENSE](LICENSE) under the MIT License. There is no official affiliation with DeepSeek, Microsoft, or Doubao; product names identify compatibility targets only.
