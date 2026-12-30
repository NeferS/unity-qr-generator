// Keeps the app available offline. The files in Build are named after their content (Player Settings > Publishing
// Settings > Name Files As Hashes), so a saved one never gets old. Everything else is asked to the network first.
const prefix = "qr-generator-";
const cacheName = prefix + "{{{ DATA_FILENAME }}}-{{{ CODE_FILENAME }}}-{{{ FRAMEWORK_FILENAME }}}";
const contentToCache = [
  "./",
  "manifest.webmanifest",
  "TemplateData/style.css",
  "TemplateData/loading.js",
  "TemplateData/NovaMono.woff2",
  "TemplateData/icons/icon-192.png",
  "Build/{{{ LOADER_FILENAME }}}",
  "Build/{{{ FRAMEWORK_FILENAME }}}",
  "Build/{{{ DATA_FILENAME }}}",
  "Build/{{{ CODE_FILENAME }}}",
];

self.addEventListener("install", event => {
  event.waitUntil(caches.open(cacheName).then(cache => cache.addAll(contentToCache)));
});

// Runs when no page uses the previous version anymore
self.addEventListener("activate", event => {
  event.waitUntil(caches.keys().then(names => Promise.all(
    names.filter(name => name.startsWith(prefix) && name !== cacheName).map(name => caches.delete(name)))));
});

async function respond(request) {
  const cache = await caches.open(cacheName);
  const saved = await cache.match(request);
  if (saved && request.url.includes("/Build/")) return saved;
  try {
    return await fetch(request);
  } catch (error) {
    if (saved) return saved;
    throw error;
  }
}

self.addEventListener("fetch", event => {
  if (event.request.method === "GET") event.respondWith(respond(event.request));
});
