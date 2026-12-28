/**
 * 自定义工具限权子进程入口（CJS，供打包 / ELECTRON_RUN_AS_NODE）。
 */
'use strict'
const fs = require('node:fs')
const path = require('node:path')
const { pathToFileURL } = require('node:url')

const DENY_LIST = new Set([
  'net', 'node:net', 'http', 'node:http', 'https', 'node:https',
  'http2', 'node:http2', 'tls', 'node:tls', 'dgram', 'node:dgram',
  'dns', 'node:dns', 'dns/promises', 'node:dns/promises',
  'child_process', 'node:child_process', 'worker_threads', 'node:worker_threads',
  'cluster', 'node:cluster', 'vm', 'node:vm', 'inspector', 'node:inspector',
  'inspector/promises', 'node:inspector/promises', 'v8', 'node:v8', 'repl', 'node:repl',
])

const Module = require('node:module')
const originalLoad = Module._load
Module._load = function patchedLoad(request, parent, isMain) {
  if (DENY_LIST.has(request)) {
    const err = new Error('ERR_ACCESS_DENIED: ' + request)
    err.code = 'ERR_ACCESS_DENIED'
    throw err
  }
  return originalLoad(request, parent, isMain)
}

function lockDownGlobals() {
  const denied = (name) => () => {
    const err = new Error('ERR_ACCESS_DENIED: ' + name)
    err.code = 'ERR_ACCESS_DENIED'
    throw err
  }
  for (const key of ['fetch', 'WebSocket', 'XMLHttpRequest']) {
    try {
      Object.defineProperty(globalThis, key, { value: denied(key), configurable: false, writable: false })
    } catch { /* ignore */ }
  }
  if (typeof process.getBuiltinModule === 'function') {
    try {
      Object.defineProperty(process, 'getBuiltinModule', { value: denied('process.getBuiltinModule'), configurable: false, writable: false })
    } catch { /* ignore */ }
  }
}

const rawStdoutWrite = process.stdout.write.bind(process.stdout)

function readStdin() {
  return new Promise((resolve, reject) => {
    const chunks = []
    process.stdin.on('data', (c) => chunks.push(Buffer.isBuffer(c) ? c : Buffer.from(c)))
    process.stdin.on('end', () => resolve(Buffer.concat(chunks).toString('utf8')))
    process.stdin.on('error', reject)
  })
}

function writeReply(reply) {
  rawStdoutWrite(JSON.stringify(reply))
}

async function main() {
  const raw = await readStdin()
  const payload = JSON.parse(raw)
  const entryAbs = path.join(payload.sealedRoot, ...String(payload.entryRel).split('/'))
  if (!fs.existsSync(entryAbs)) {
    writeReply({ ok: false, content: '封印入口不存在：' + payload.entryRel, summary: '入口缺失' })
    return
  }
  lockDownGlobals()
  // 用户代码的 console.log / stdout 改道 stderr，防止污染或伪造 JSON 回包
  process.stdout.write = process.stderr.write.bind(process.stderr)
  const loaded = await import(pathToFileURL(entryAbs).href + '?seal=' + Date.now().toString(36))
  const executable = loaded && loaded.default
  if (!executable || typeof executable !== 'object' || typeof executable.run !== 'function') {
    writeReply({ ok: false, content: '缺少 default.run', summary: '结构不对' })
    return
  }
  const timeoutMs = Math.max(1000, Math.min(300_000, Number(payload.timeoutMs) || 30_000))
  try {
    const value = await Promise.resolve(
      executable.run(payload.args, {
        workspaceRoot: payload.workspaceRoot,
        sealedRoot: payload.sealedRoot,
        signal: AbortSignal.timeout(timeoutMs),
      }),
    )
    let content
    if (typeof value === 'string') content = value
    else if (value && typeof value === 'object' && typeof value.content === 'string') content = value.content
    else content = JSON.stringify(value ?? null, null, 2)
    let summary = '执行完成'
    if (value && typeof value === 'object' && typeof value.summary === 'string') summary = String(value.summary).slice(0, 120)
    writeReply({ ok: true, content, summary })
  } catch (err) {
    writeReply({ ok: false, content: err instanceof Error ? err.message : String(err), summary: '执行失败' })
  }
}

main().catch((err) => {
  writeReply({ ok: false, content: err instanceof Error ? err.message : String(err), summary: 'worker 失败' })
  process.exitCode = 1
})
