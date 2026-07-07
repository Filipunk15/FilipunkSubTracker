self.addEventListener("fetch", () => {});

self.addEventListener("notificationclick", event => {
    event.notification.close();
    event.waitUntil(
        clients.matchAll({ type: "window" }).then(list =>
            list.length > 0 ? list[0].focus() : clients.openWindow("/dashboard")
        )
    );
});
