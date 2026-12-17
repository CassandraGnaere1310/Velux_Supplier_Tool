using System.Net.Http.Json;

namespace Velux.Client.Model;

// En fejl fra API'et, fx "The price cannot be negative." Vises som fejlbesked på siden.
public class ApiException(List<string> errors) : Exception(string.Join(" ", errors))
{
    public List<string> Errors { get; } = errors;
}

// Hjælpemetoder til at kalde API'et. Svarer API'et med en fejl, kastes en ApiException.
internal static class HttpExtensions
{
    // Kaster en ApiException, hvis svaret ikke er OK.
    public static async Task EnsureSuccessOrThrowAsync(this HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode) return;

        // API'et sender normalt en liste med fejlbeskeder.
        List<string>? errors = null;
        try
        {
            errors = await response.Content.ReadFromJsonAsync<List<string>>(JsonDefaults.Options);
        }
        catch
        {
            // Svaret var ikke en liste med beskeder; så bruges en standardbesked nedenfor.
        }

        if (errors is null || errors.Count == 0)
        {
            var message = (int)response.StatusCode switch
            {
                401 => "You are not logged in, or your session has expired. Log in again.",
                403 => "You do not have permission to do this.",
                404 => "Not found.",
                var code => $"The server returned an error ({code})."
            };
            errors = [message];
        }

        throw new ApiException(errors);
    }

    // GET: henter data.
    public static async Task<T> GetOrThrowAsync<T>(this HttpClient http, string url)
    {
        var response = await http.GetAsync(url);
        await response.EnsureSuccessOrThrowAsync();
        return (await response.Content.ReadFromJsonAsync<T>(JsonDefaults.Options))!;
    }

    // POST eller PUT med JSON, der returnerer data.
    public static async Task<T> SendOrThrowAsync<T>(this HttpClient http, HttpMethod method, string url, object body)
    {
        var response = await SendJsonAsync(http, method, url, body);
        return (await response.Content.ReadFromJsonAsync<T>(JsonDefaults.Options))!;
    }

    // POST eller PUT med JSON, uden svar.
    public static async Task SendOrThrowAsync(this HttpClient http, HttpMethod method, string url, object body) =>
        await SendJsonAsync(http, method, url, body);

    // Uploader en fil.
    public static async Task<T> PostFileOrThrowAsync<T>(this HttpClient http, string url, Stream content, string fileName)
    {
        using var form = new MultipartFormDataContent();
        form.Add(new StreamContent(content), "file", fileName);
        var response = await http.PostAsync(url, form);
        await response.EnsureSuccessOrThrowAsync();
        return (await response.Content.ReadFromJsonAsync<T>(JsonDefaults.Options))!;
    }

    private static async Task<HttpResponseMessage> SendJsonAsync(HttpClient http, HttpMethod method, string url, object body)
    {
        var request = new HttpRequestMessage(method, url) { Content = JsonContent.Create(body, options: JsonDefaults.Options) };
        var response = await http.SendAsync(request);
        await response.EnsureSuccessOrThrowAsync();
        return response;
    }
}
