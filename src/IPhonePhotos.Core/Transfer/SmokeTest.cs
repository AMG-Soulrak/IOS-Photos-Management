using System.Text;
using IPhonePhotos.Core.Backends;
using IPhonePhotos.Core.Manifest;
using IPhonePhotos.Core.Models;
using IPhonePhotos.Core.Organize;

namespace IPhonePhotos.Core.Transfer;

/// <summary>Resultado de la prueba de humo: texto para leer y si todo salió bien.</summary>
public sealed record SmokeReport(bool Ok, string Text, string Folder);

/// <summary>
/// «Prueba de humo guiada»: copia 20 archivos repartidos por todo el dispositivo a una carpeta temporal del PC, los verifica
/// (hash local y comparación con el original) y resume qué funcionó. Solo lee del dispositivo; lo único que escribe es esa carpeta temporal.
/// </summary>
public static class SmokeTest
{
    public const int Files = 20;

    public static async Task<SmokeReport> RunAsync(BackendSelector selector, ActivityLog log, DeviceDescriptor device,
        IProgress<TransferProgress>? progress, IProgress<string>? status, CancellationToken ct)
    {
        var folder = Path.Combine(Path.GetTempPath(), "iphotos-humo-" + Guid.NewGuid().ToString("N")[..8]);
        var sb = new StringBuilder();
        var ok = true;
        void Line(bool good, string text) { sb.AppendLine((good ? "✓ " : "✗ ") + text); ok &= good; }

        var summary = await new TransferSession(selector, log).RunAsync(device,
            new TransferOptions { DestinationRoot = folder, MaxFiles = Files, Adopt = AdoptMode.None }, progress, status, ct).ConfigureAwait(false);
        Line(summary.Copied > 0 && summary.Failed == 0,
            $"Copia: {summary.Copied} archivos ({Format.Bytes(summary.BytesCopied)}) en {Format.Duration(summary.Duration)}, {summary.Failed} con error. " +
            $"Técnica: {(summary.TechniquesUsed.Count > 0 ? string.Join(", ", summary.TechniquesUsed) : "ninguna")}.");
        if (summary.Copied == 0) return new SmokeReport(false, sb.ToString().TrimEnd(), folder);

        status?.Report("Verificando lo copiado…");
        var (backend, _) = await selector.OpenBestAsync(device, false, ct).ConfigureAwait(false);
        using (backend)
        using (var store = ManifestStore.Open(folder))
        {
            var svc = new VerificationService(log);
            var local = await svc.VerifyLocalAsync(store, folder, true, progress, ct).ConfigureAwait(false);
            Line(local.Corrupt + local.MissingLocal == 0, $"Verificación en el PC: {local.Verified} correctos, {local.Corrupt} dañados, {local.MissingLocal} que faltan.");
            var deep = await svc.VerifyDeepAsync(backend, store, folder, progress, ct).ConfigureAwait(false);
            Line(deep.Corrupt == 0, $"Comparación con el original: {deep.Verified} idénticos, {deep.Corrupt} con diferencias.");
        }

        var all = MediaScanner.Scan(folder, ct, includeAlbums: true);
        int Count(params string[] ext) => all.Count(f => ext.Contains(Path.GetExtension(f.RelativePath), StringComparer.OrdinalIgnoreCase));
        sb.AppendLine($"· Tipos copiados: {Count(".heic", ".heif")} HEIC, {Count(".jpg", ".jpeg")} JPG, {Count(".png")} PNG, {Count(".mov", ".mp4")} vídeos, {Count(".aae")} .AAE (ediciones).");

        var stills = all.Where(f => PhotoInfoReader.IsStill(f.RelativePath)).ToList();
        if (stills.Count > 0)
        {
            status?.Report("Leyendo fechas y lugares…");
            var info = PhotoInfoReader.ReadAll(folder, stills, null, ct);
            var withDate = info.Values.Count(i => i.Taken != null);
            var withGps = info.Values.Count(i => i.Lat != null);
            Line(withDate == stills.Count, $"Fecha de toma leída en {withDate} de {stills.Count} fotos ({withGps} con GPS).");
        }

        var longest = all.Count == 0 ? 0 : all.Max(f => Path.GetFullPath(Path.Combine(folder, f.RelativePath)).Length);
        sb.AppendLine($"· Ruta más larga copiada: {longest} caracteres (el límite clásico de Windows es 260).");
        if (summary.HeicReadable == false) Line(false, "Windows no puede abrir HEIC en este PC (faltan las «Extensiones de imagen HEIF»).");
        sb.AppendLine().AppendLine(ok ? "Todo bien: ya puedes hacer la copia completa." : "Hay algo que revisar antes de la copia completa (mira las líneas con ✗ y la «Ayuda de conexión»).");
        return new SmokeReport(ok, sb.ToString().TrimEnd(), folder);
    }
}
