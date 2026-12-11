using System.Net.Http;
using System.Text.Json;

namespace IPhonePhotos.Core;

/// <summary>
/// «¿Hay una versión nueva?»: SOLO se consulta cuando el usuario pulsa el botón (nunca sola). Pide a GitHub la última Release
/// del repositorio y compara el número; no envía nada del usuario ni descarga ni instala nada.
/// </summary>
public static class UpdateCheck
{
    public const string ApiUrl = "https://api.github.com/repos/AMG-Soulrak/IOS-Photos-Management/releases/latest";

    public sealed record Result(bool Ok, bool Newer, string Latest, string PageUrl, string Message);

    /// <summary>True si la etiqueta («v1.8.0», «1.8») es una versión mayor que <paramref name="current"/>.</summary>
    public static bool IsNewer(string tag, Version current)
        => Version.TryParse(tag.Trim().TrimStart('v', 'V'), out var latest) && latest > current;

    public static async Task<Result> CheckAsync(Version current, CancellationToken ct, HttpMessageHandler? handler = null)
    {
        try
        {
            using var http = handler == null ? new HttpClient() : new HttpClient(handler);
            http.Timeout = TimeSpan.FromSeconds(15);
            http.DefaultRequestHeaders.UserAgent.ParseAdd("IOSPhotos-update-check"); // GitHub exige un User-Agent; no lleva datos del usuario
            using var response = await http.GetAsync(ApiUrl, ct).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
                return new Result(false, false, "", "", $"No se pudo consultar (GitHub respondió {(int)response.StatusCode}). Si el repositorio es privado, no hay forma de comprobarlo desde aquí.");
            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false));
            var tag = doc.RootElement.GetProperty("tag_name").GetString() ?? "";
            var url = doc.RootElement.TryGetProperty("html_url", out var u) ? u.GetString() ?? "" : "";
            var newer = IsNewer(tag, current);
            return new Result(true, newer, tag, url, newer ? $"Hay una versión nueva: {tag}." : $"Tienes la última versión ({tag}).");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or KeyNotFoundException or InvalidOperationException)
        {
            return new Result(false, false, "", "", "No se pudo consultar: " + ex.Message);
        }
    }
}
