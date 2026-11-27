/**
 * Sends a request to the server and returns the parsed JSON response.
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

    return await response.json();
}

export const api = {
    getContent: () => request("GET", "/api/content"),

    getPresets: () => request("GET", "/api/presets"),
    savePresets: (presets) => request("PUT", "/api/presets", presets),

    getKnownNames: () => request("GET", "/api/players"),
    mergeKnownNames: (names) => request("POST", "/api/players", names),
    removeKnownName: (name) => request("DELETE", `/api/players/${encodeURIComponent(name)}`),

    getSettings: () => request("GET", "/api/settings"),
    saveSettings: (settings) => request("PUT", "/api/settings", settings),
};
