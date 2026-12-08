// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.
let installPrompt;
const installButton = document.querySelector("#install-app");

if (installButton) {
    window.addEventListener("beforeinstallprompt", event => {
        event.preventDefault();
        installPrompt = event;
        installButton.hidden = false;
    });

    installButton.addEventListener("click", async () => {
        if (!installPrompt) return;
        await installPrompt.prompt();
        installPrompt = null;
        installButton.hidden = true;
    });

    window.addEventListener("appinstalled", () => installButton.hidden = true);
}

document.querySelectorAll("[data-braille-save]").forEach(link => {
    link.addEventListener("click", async event => {
        if (!window.showSaveFilePicker) return;

        event.preventDefault();
        try {
            const file = await window.showSaveFilePicker({
                suggestedName: link.dataset.filename,
                types: [{ description: "HTML-bestand", accept: { "text/html": [".html"] } }],
                excludeAcceptAllOption: true
            });
            const response = await fetch(link.href);
            if (!response.ok) throw new Error("Download mislukt");
            const writable = await file.createWritable();
            await writable.write(await response.blob());
            await writable.close();
        } catch (error) {
            if (error.name !== "AbortError") {
                const fallback = document.createElement("a");
                fallback.href = link.href;
                fallback.download = link.dataset.filename;
                fallback.click();
            }
        }
    });
});
