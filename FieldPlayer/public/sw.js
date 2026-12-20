const SHELL_CACHE = 'dead-earth-shell-v1'
const RUNTIME_CACHE = 'dead-earth-runtime-v1'
const CACHE_PREFIX = 'dead-earth-'
const SHELL_URLS = ['/', '/index.html', '/manifest.webmanifest', '/pwa-icon.svg', '/pwa-192.png', '/pwa-512.png', '/apple-touch-icon.png']

self.addEventListener('install', (event) => {
  event.waitUntil(
    caches.open(SHELL_CACHE)
      .then((cache) => cache.addAll(SHELL_URLS))
      .then(() => self.skipWaiting()),
  )
})

self.addEventListener('activate', (event) => {
  event.waitUntil(
    caches.keys()
      .then((keys) => Promise.all(keys
        .filter((key) => key.startsWith(CACHE_PREFIX) && ![SHELL_CACHE, RUNTIME_CACHE].includes(key))
        .map((key) => caches.delete(key))))
      .then(() => self.clients.claim()),
  )
})

self.addEventListener('message', (event) => {
  if (event.data === 'SKIP_WAITING') self.skipWaiting()
})

self.addEventListener('fetch', (event) => {
  const request = event.request
  if (request.method !== 'GET' || request.url.startsWith('chrome-extension:')) return
  const url = new URL(request.url)
  if (url.origin !== self.location.origin) return

  if (request.mode === 'navigate') {
    event.respondWith(
      fetch(request)
        .then((response) => {
          if (response.ok) {
            const copy = response.clone()
            caches.open(SHELL_CACHE).then((cache) => cache.put('/index.html', copy)).catch(() => {})
          }
          return response
        })
        .catch(async () => (await caches.match('/index.html')) || new Response('Field edition is not cached yet. Open it once while online.', {
          status: 503,
          headers: { 'Content-Type': 'text/plain; charset=utf-8' },
        })),
    )
    return
  }

  // Download-and-cache on first use: the 3D scene is about 35 MB, so avoid a
  // surprise bulk download at install time. Subsequent offline runs reuse it.
  event.respondWith(
    caches.open(RUNTIME_CACHE).then(async (cache) => {
      try {
        const response = await fetch(request)
        if (response.ok && response.type === 'basic' && !request.headers.has('range')) {
          cache.put(request, response.clone()).catch(() => {})
        }
        return response
      } catch {
        return (await cache.match(request)) || new Response('', { status: 504, statusText: 'Offline asset not cached' })
      }
    }),
  )
})
