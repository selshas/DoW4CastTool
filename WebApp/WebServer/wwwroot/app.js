const textDataElement = document.getElementById("textData");
const saveButton = document.getElementById("saveButton");
const statusElement = document.getElementById("status");

/**
 * Loads the latest saved data from the server.
 */
async function loadData() {
    statusElement.textContent = "Loading...";

    try {
        const response = await fetch("/api/data");
        if (!response.ok)
            throw new Error(response.status + " " + response.statusText);

        const data = await response.json();
        textDataElement.value = data.text;
        statusElement.textContent = "Loaded.";
    } catch (error) {
        statusElement.textContent = "Load failed: " + error.message;
    }

    return;
}

/**
 * Sends the current data to the server to be saved.
 */
async function saveData() {
    saveButton.disabled = true;
    statusElement.textContent = "Saving...";

    try {
        const response = await fetch("/api/data", {
            method: "PUT",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({ text: textDataElement.value }),
        });
        if (!response.ok)
            throw new Error(response.status + " " + response.statusText);

        // TODO: Notify the Overlay that fresh data is available.
        statusElement.textContent = "Saved at " + new Date().toLocaleTimeString();
    } catch (error) {
        statusElement.textContent = "Save failed: " + error.message;
    } finally {
        saveButton.disabled = false;
    }

    return;
}

saveButton.addEventListener("click", saveData);
loadData();
