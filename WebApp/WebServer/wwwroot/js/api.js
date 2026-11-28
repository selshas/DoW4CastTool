/**
 * Sends a request to the server and returns the parsed JSON response, or null for an empty one (204 No Content).
 */
async function request(method, url, body) {
    const hasBody = (body !== undefined);
    const response = await fetch(url, {
        method: method,
        headers: (hasBody) ? { "Content-Type": "application/json" } : {},
        body: (hasBody) ? JSON.stringify(body) : undefined,
    });
    if (!response.ok)
        throw new Error(`${method} ${url}: ${response.status} ${response.statusText}`);

    if (response.status === 204)
        return null;

    return await response.json();
}

export const api = {
    getContent: () => request("GET", "/api/content"),
    getPlayerPalette: () => request("GET", "/shared/PlayerPalette.json"), // The player colours, shared with the overlay.

    getPresets: () => request("GET", "/api/presets"),
    savePresets: (presets) => request("PUT", "/api/presets", presets),

    getKnownNames: () => request("GET", "/api/players"),
    mergeKnownNames: (names) => request("POST", "/api/players", names),
    removeKnownName: (name) => request("DELETE", `/api/players/${encodeURIComponent(name)}`),

    getSettings: () => request("GET", "/api/settings"),
    saveSettings: (settings) => request("PUT", "/api/settings", settings),

    // Sends the match to the overlay. Throws when no overlay is connected (409 Conflict).
    sendMatchToOverlay: (match) => request("POST", "/api/overlay/match", match),

    // Calls onChange(status) with the overlay's { connected, missedHeartbeats, maxMissedHeartbeats }: now, then on each change.
    // Lost server: not connected (the browser reconnects to it by itself).
    watchOverlayStatus: (onChange) => {
        const source = new EventSource("/api/overlay/status");
        source.onmessage = (event) => onChange(JSON.parse(event.data));
        source.onerror = () => onChange({ connected: false, missedHeartbeats: 0, maxMissedHeartbeats: 0 });
    },
};
