// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.
document.querySelectorAll("[data-braille-save]").forEach(link => {
    link.addEventListener("click", async event => {
        if (!window.showSaveFilePicker) return;

        event.preventDefault();
        try {
            const file = await window.showSaveFilePicker({ suggestedName: link.dataset.filename });
            const response = await fetch(link.href);
            if (!response.ok) throw new Error("Download mislukt");
            const writable = await file.createWritable();
            await writable.write(await response.blob());
            await writable.close();
        } catch (error) {
            if (error.name !== "AbortError") {
                const fallback = document.createElement("a");
                fallback.href = link.href;
                fallback.click();
            }
        }
    });
});
