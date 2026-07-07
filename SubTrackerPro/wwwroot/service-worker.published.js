self.importScripts("./service-worker-assets.js");

const CACHE = "stp-" + self.assetsManifest.version;

self.addEventListener("install", e => {
    e.waitUntil(onInstall());
});
self.addEventListener("activate", e => {
    e.waitUntil(onActivate());
});
self.addEventListener("fetch", e => {
    e.respondWith(onFetch(e));
});
self.addEventListener("notificationclick", e => {
    e.notification.close();
    e.waitUntil(
        clients.matchAll({ type: "window" }).then(l =>
            l.length > 0 ? l[0].focus() : clients.openWindow("/dashboard")
        )
    );
});

async function onInstall() {
    self.skipWaiting();
    const reqs = self.assetsManifest.assets
        .filter(a => a.url !== "service-worker-assets.js")
        .map(a => new Request(a.url, { integrity: a.hash, cache: "no-cache" }));
    const cache = await caches.open(CACHE);
    await cache.addAll(reqs);
}

async function onActivate() {
    const keys = await caches.keys();
    await Promise.all(keys.filter(k => k !== CACHE).map(k => caches.delete(k)));
    await clients.claim();
}

async function onFetch(event) {
    if (event.request.method !== "GET") return fetch(event.request);
    const url = event.request.mode === "navigate" ? "/" : event.request.url;
    return (await caches.match(url)) || fetch(event.request);
}
