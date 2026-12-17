// Små hjælpefunktioner, der kaldes fra Blazor (Model/FileSaver.cs). De gemmer en fil på brugerens computer.
window.veluxApp = {
    downloadText: function (fileName, text) {
        // BOM-tegnet får Excel til at læse æ, ø, å og CO₂ korrekt
        const blob = new Blob(["﻿" + text], { type: "text/csv;charset=utf-8" });
        veluxApp.saveBlob(fileName, blob);
    },
    downloadBase64: function (fileName, base64) {
        const bytes = Uint8Array.from(atob(base64), c => c.charCodeAt(0));
        veluxApp.saveBlob(fileName, new Blob([bytes]));
    },
    saveBlob: function (fileName, blob) {
        const url = URL.createObjectURL(blob);
        const a = document.createElement("a");
        a.href = url;
        a.download = fileName;
        document.body.appendChild(a);
        a.click();
        a.remove();
        setTimeout(() => URL.revokeObjectURL(url), 1000);
    }
};
