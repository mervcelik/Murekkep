// API günlüğündeki "HTTP GET /yol responded 200" satırlarından: hangi uç 2xx gördü, 5xx var mı?
import { readFileSync } from 'node:fs'
const [log, dir] = process.argv.slice(2)
const patterns = JSON.parse(readFileSync(`${dir}/uclar.json`, 'utf8')).map((name) => {
  const [method, path] = name.split(' ')
  return { name, method, re: new RegExp(`^${path.replace(/\{\w+\}/g, '[^/]+')}/?$`, 'i'), literal: !path.includes('{'), codes: {} }
}).sort((a, b) => b.literal - a.literal)
const errors = {}
let total = 0
for (const [, method, path, code] of readFileSync(log, 'utf8').matchAll(/HTTP (\w+) (\S+) responded (\d+)/g)) {
  total++
  const hit = patterns.find((p) => p.method === method && p.re.test(path))
  if (hit) hit.codes[code] = (hit.codes[code] ?? 0) + 1
  if (code >= 500) errors[`${method} ${path} ${code}`] = (errors[`${method} ${path} ${code}`] ?? 0) + 1
}
const missed = patterns.filter((p) => !Object.keys(p.codes).some((c) => c < 400))
console.log(`İstek: ${total} · 2xx alan uç: ${patterns.length - missed.length}/${patterns.length}`)
for (const p of missed) console.log(`  2xx yok: ${p.name} ${JSON.stringify(p.codes)}`)
console.log('5xx:', Object.keys(errors).length ? errors : 'yok')
