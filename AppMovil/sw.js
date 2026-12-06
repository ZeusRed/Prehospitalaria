// Service Worker de AppMovil.
// IMPORTANTE: al cambiar cualquier archivo de AppMovil, sube VERSION para que los
// navegadores descarguen la nueva versión. IndexedDB (registros y borradores) nunca se borra aquí.
const VERSION = 'v5';
const SHELL_CACHE = `prehospitalaria-shell-${VERSION}`;
const APP_SHELL = [
  './',
  './index.html',
  './offline.html',
  './manifest.webmanifest',
  './css/app.css',
  './js/config.js',
  './js/db.js',
  './js/sync.js',
  './js/app.js',
  './assets/logo.jpeg',
  './assets/icons/icon-192.png',
  './assets/icons/icon-512.png'
];

self.addEventListener('install', event => {
  event.waitUntil(
    caches.open(SHELL_CACHE)
      .then(cache => cache.addAll(APP_SHELL))
      .then(() => self.skipWaiting())
  );
});

self.addEventListener('activate', event => {
  event.waitUntil((async () => {
    // Solo borra cachés propias de versiones anteriores.
    for (const key of await caches.keys()) {
      if (key.startsWith('prehospitalaria-shell-') && key !== SHELL_CACHE) await caches.delete(key);
    }
    await self.clients.claim();
  })());
});

self.addEventListener('fetch', event => {
  const request = event.request;
  if (request.method !== 'GET') return;
  const url = new URL(request.url);
  // Recursos externos y la API nunca pasan por caché: la API contiene datos clínicos.
  if (url.origin !== self.location.origin) return;
  if (url.pathname.includes('/api/')) return;

  // Navegación: red primero; si no hay red, la última copia del app shell.
  if (request.mode === 'navigate') {
    event.respondWith(
      fetch(request)
        .then(response => {
          const copy = response.clone();
          caches.open(SHELL_CACHE).then(cache => cache.put('./index.html', copy));
          return response;
        })
        .catch(() => caches.match('./index.html').then(r => r || caches.match('./offline.html')))
    );
    return;
  }

  // Recursos estáticos: caché primero; si no existen, red y guardar la copia.
  event.respondWith(
    caches.match(request).then(cached => cached || fetch(request).then(response => {
      if (response.ok && response.type === 'basic') {
        const copy = response.clone();
        caches.open(SHELL_CACHE).then(cache => cache.put(request, copy));
      }
      return response;
    }))
  );
});
