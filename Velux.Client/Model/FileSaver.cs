using Microsoft.JSInterop;

namespace Velux.Client.Model;

// Gemmer en fil på brugerens computer via en lille JavaScript-funktion (wwwroot/js/app.js).
public class FileSaver(IJSRuntime js)
{
    // Bruges til CSV-eksport.
    public ValueTask SaveTextAsync(string fileName, string text) =>
        js.InvokeVoidAsync("veluxApp.downloadText", fileName, text);

    // Bruges til at hente et uploadet dokument.
    public ValueTask SaveBytesAsync(string fileName, byte[] content) =>
        js.InvokeVoidAsync("veluxApp.downloadBase64", fileName, Convert.ToBase64String(content));
}
