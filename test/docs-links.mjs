// 零依赖门面检查：Markdown 中的相对链接与图片都必须指向仓库里真实存在的文件；
// 指向本仓库 Markdown 的 #锚点 也必须能在对应文档的标题中找到。
// 外部网页链接由 CI/发布前人工或独立链接检查工具验证，本脚本不发网络请求。
import {readdir, readFile, stat} from 'node:fs/promises'
import {dirname, extname, relative, resolve} from 'node:path'
import {fileURLToPath} from 'node:url'

const root = resolve(dirname(fileURLToPath(import.meta.url)), '..')
const skip = new Set(['.git', 'node_modules', 'bin', 'dist', 'coverage'])

async function walk(dir) {
  const out = []
  for (const entry of await readdir(dir, {withFileTypes: true})) {
    if (skip.has(entry.name)) continue
    const full = resolve(dir, entry.name)
    if (entry.isDirectory()) out.push(...await walk(full))
    else if (entry.name.endsWith('.md')) out.push(full)
  }
  return out
}

function slug(title) {
  return title.trim().toLowerCase()
    .replace(/`([^`]*)`/g, '$1')
    .replace(/\[([^\]]+)\]\([^)]*\)/g, '$1')
    .replace(/[^\p{L}\p{N}\p{M}\s_-]/gu, '')
    .replace(/\s/g, '-')
}

function headings(text) {
  const seen = new Map()
  const anchors = new Set()
  let fenced = false
  for (const line of text.split(/\r?\n/)) {
    if (/^\s*(```|~~~)/.test(line)) { fenced = !fenced; continue }
    if (fenced) continue
    const match = /^#{1,6}\s+(.+?)\s*#*\s*$/.exec(line)
    if (!match) continue
    const base = slug(match[1])
    const count = seen.get(base) || 0
    seen.set(base, count + 1)
    anchors.add(count ? `${base}-${count}` : base)
  }
  return anchors
}

const files = await walk(root)
const anchorsByFile = new Map()
for (const file of files) anchorsByFile.set(file, headings(await readFile(file, 'utf8')))
const missing = []
const badAnchors = []
let checked = 0
let anchorChecked = 0
for (const file of files) {
  const text = await readFile(file, 'utf8')
  let fenced = false
  for (const line of text.split(/\r?\n/)) {
    if (/^\s*(```|~~~)/.test(line)) { fenced = !fenced; continue }
    if (fenced) continue
    for (const match of line.matchAll(/!?\[[^\]\r\n]*\]\(([^)\r\n]+)\)/g)) {
      let target = match[1].trim()
      if (target.startsWith('<') && target.endsWith('>')) target = target.slice(1, -1)
      else target = target.split(/\s+/)[0]
      if (/^[a-z][a-z\d+.-]*:/i.test(target)) continue
      const hash = target.indexOf('#')
      const path = hash >= 0 ? target.slice(0, hash) : target
      const fragment = hash >= 0 ? target.slice(hash + 1) : ''
      if (!path && !fragment) continue
      const full = path ? resolve(dirname(file), decodeURIComponent(path)) : file
      checked++
      let ok = true
      try { await stat(full) } catch { ok = false; missing.push(`${relative(root, file)} -> ${target}`) }
      if (ok && fragment && extname(full).toLowerCase() === '.md') {
        anchorChecked++
        let decoded = fragment
        try { decoded = decodeURIComponent(fragment) } catch {}
        if (!anchorsByFile.get(full)?.has(decoded.toLowerCase())) {
          badAnchors.push(`${relative(root, file)} -> ${target}`)
        }
      }
    }
  }
}

if (missing.length) console.error(`Missing local Markdown targets (${missing.length}):\n${missing.join('\n')}`)
if (badAnchors.length) console.error(`Missing Markdown heading anchors (${badAnchors.length}):\n${badAnchors.join('\n')}`)
if (missing.length || badAnchors.length) process.exitCode = 1
else console.log(`Markdown links OK: ${checked} targets in ${files.length} files; ${anchorChecked} heading anchors verified`)
