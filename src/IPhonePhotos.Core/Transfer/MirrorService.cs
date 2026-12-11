using System.Security.Cryptography;

namespace IPhonePhotos.Core.Transfer;

public sealed record MirrorResult(int Copied, int Skipped, int Failed, long Bytes, IReadOnlyList<string> Problems);

/// <summary>
/// Espejo de la biblioteca a un segundo destino (p. ej. un disco externo). Solo AÑADE: copia lo que falta o ha cambiado de
/// tamaño, comprueba cada archivo copiado con SHA-256 y nunca borra ni sobrescribe nada del espejo sin verificar.
/// shortcut: compara por tamaño (no por hash) lo que ya está en el espejo; la verificación a fondo del espejo, cuando haga falta.
/// </summary>
public static class MirrorService
{
    public const string MarkerName = ".iphotos-espejo.txt";
    private const string MetaFolder = ".iphotos";

    public static string? LastMirror(string mirrorRoot)
        => File.Exists(Path.Combine(mirrorRoot, MarkerName)) ? Path.Combine(mirrorRoot, MarkerName) : null;

    public static async Task<MirrorResult> RunAsync(string source, string mirror, IProgress<(int Done, int Total)>? progress, CancellationToken ct)
    {
        source = Path.GetFullPath(source).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        mirror = Path.GetFullPath(mirror).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        if (string.Equals(source, mirror, StringComparison.OrdinalIgnoreCase)
            || mirror.StartsWith(source + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
            || source.StartsWith(mirror + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("El segundo destino no puede ser la misma carpeta de fotos ni estar dentro (ni contenerla).");
        Directory.CreateDirectory(mirror);

        var files = Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories)
            .Where(f => !Path.GetRelativePath(source, f).StartsWith(MetaFolder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            .ToList();
        int copied = 0, skipped = 0, done = 0;
        long bytes = 0;
        var problems = new List<string>();
        foreach (var file in files)
        {
            ct.ThrowIfCancellationRequested();
            var rel = Path.GetRelativePath(source, file);
            var target = Path.Combine(mirror, rel);
            try
            {
                var info = new FileInfo(file);
                if (File.Exists(target) && new FileInfo(target).Length == info.Length) skipped++;
                else
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                    var tmp = target + ".tmp";
                    File.Copy(file, tmp, overwrite: true);
                    if (!await SameHashAsync(file, tmp, ct).ConfigureAwait(false))
                    {
                        File.Delete(tmp);
                        problems.Add($"{rel}: la copia no coincide con el original.");
                        continue;
                    }
                    File.SetLastWriteTime(tmp, info.LastWriteTime);
                    File.Move(tmp, target, overwrite: true);
                    copied++;
                    bytes += info.Length;
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                problems.Add($"{rel}: {ex.Message}");
            }
            finally { progress?.Report((++done, files.Count)); }
        }
        if (problems.Count == 0) File.WriteAllText(Path.Combine(mirror, MarkerName), DateTime.Now.ToString("o"));
        return new MirrorResult(copied, skipped, problems.Count, bytes, problems);
    }

    private static async Task<bool> SameHashAsync(string a, string b, CancellationToken ct)
    {
        await using var fa = File.OpenRead(a);
        await using var fb = File.OpenRead(b);
        var ha = await SHA256.HashDataAsync(fa, ct).ConfigureAwait(false);
        var hb = await SHA256.HashDataAsync(fb, ct).ConfigureAwait(false);
        return ha.AsSpan().SequenceEqual(hb);
    }
}
