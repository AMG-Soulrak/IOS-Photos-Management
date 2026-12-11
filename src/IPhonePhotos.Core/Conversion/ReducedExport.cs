using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace IPhonePhotos.Core.Conversion;

/// <summary>
/// Exporta COPIAS reducidas (JPG de como mucho <c>maxSide</c> píxeles por el lado largo) para enviar por mensajería.
/// Los originales no se tocan y el resultado va a otra carpeta. No conserva GPS (a propósito: se comparte).
/// </summary>
public static class ReducedExport
{
    public static ConversionResult Run(string root, IEnumerable<string> relativePaths, string targetFolder, int maxSide, int quality,
        IProgress<(int Done, int Total)>? progress, CancellationToken ct)
    {
        Directory.CreateDirectory(targetFolder);
        var list = relativePaths.ToList();
        int converted = 0, done = 0;
        var failed = new List<string>();
        foreach (var rel in list)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                var target = UniquePath(targetFolder, Path.GetFileNameWithoutExtension(rel) + ".jpg");
                Resize(Path.Combine(root, rel), target, maxSide, quality);
                converted++;
            }
            catch (Exception ex) when (ex is IOException or NotSupportedException or InvalidOperationException or UnauthorizedAccessException or System.Runtime.InteropServices.COMException)
            {
                failed.Add($"{rel}: {ex.Message}");
            }
            progress?.Report((++done, list.Count));
        }
        return new ConversionResult(converted, 0, failed);
    }

    public static void Resize(string src, string dest, int maxSide, int quality)
    {
        using var input = File.OpenRead(src);
        BitmapSource frame = BitmapDecoder.Create(input, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
        var longest = Math.Max(frame.PixelWidth, frame.PixelHeight);
        if (longest > maxSide)
        {
            var scale = (double)maxSide / longest;
            frame = new TransformedBitmap(frame, new ScaleTransform(scale, scale));
        }
        var encoder = new JpegBitmapEncoder { QualityLevel = quality };
        encoder.Frames.Add(BitmapFrame.Create(frame));
        using var output = File.Create(dest);
        encoder.Save(output);
    }

    private static string UniquePath(string folder, string name)
    {
        var path = Path.Combine(folder, name);
        for (var n = 2; File.Exists(path); n++)
            path = Path.Combine(folder, $"{Path.GetFileNameWithoutExtension(name)} ({n}){Path.GetExtension(name)}");
        return path;
    }
}
