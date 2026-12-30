import { cp, mkdir, writeFile } from 'node:fs/promises'

const origin = process.env.RENDER_API_ORIGIN ?? ''
if (!/^https:\/\/[a-z0-9-]+\.onrender\.com$/.test(origin)) {
  throw new Error('RENDER_API_ORIGIN must be the staging service HTTPS origin on onrender.com.')
}

const output = new URL('../../.vercel/output/', import.meta.url)
await mkdir(output, { recursive: true })
await cp(new URL('../../web/dist/', import.meta.url), new URL('static/', output), {
  recursive: true,
})

const config = {
  version: 3,
  routes: [
    { src: '^/api/(.*)$', dest: `${origin}/api/$1` },
    { handle: 'filesystem' },
    { src: '^/(.*)$', dest: '/index.html' },
  ],
}

await writeFile(new URL('config.json', output), JSON.stringify(config))
