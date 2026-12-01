using System.Diagnostics;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using IPhonePhotos.Core.Manifest;
using IPhonePhotos.Core.Organize;
using Xunit;
using Xunit.Abstractions;

namespace IPhonePhotos.Tests;

/// <summary>
/// Mide cuánto cuesta «Repetidas» por foto y cuánto de eso es abrir el archivo solo para leer sus dimensiones
/// (Compute abre cada archivo dos veces: cabecera y píxeles). Fuera de CI (Category=Perf):
///   dotnet test --filter Category=Perf --logger "console;verbosity=detailed"
/// Con JPEG sintético 4032×3024; el códec HEIF puede comportarse distinto (no hay HEIC de prueba en esta máquina).
/// </summary>
[Trait("Category", "Perf")]
public class DuplicatePerfTests
{
    private readonly ITestOutputHelper _out;
    public DuplicatePerfTests(ITestOutputHelper output) => _out = output;

    private static byte[] BigJpeg()
    {
        const int w = 4032, h = 3024;
        var px = new byte[w * h * 3];
        var rnd = new Random(7);
        for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
            {
                var i = (y * w + x) * 3;
                px[i] = (byte)(x * 255 / w); px[i + 1] = (byte)(y * 255 / h); px[i + 2] = (byte)(rnd.Next(40) + ((x / 64 + y / 64) % 2) * 120);
            }
        var enc = new JpegBitmapEncoder { QualityLevel = 90 };
        enc.Frames.Add(BitmapFrame.Create(BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgr24, null, px, w * 3)));
        using var ms = new MemoryStream();
        enc.Save(ms);
        return ms.ToArray();
    }

    [Fact]
    public void Repeated_photos_cost_per_file_and_share_of_the_header_open()
    {
        const int n = 120;
        using var sb = new Sandbox();
        var jpeg = BigJpeg();
        var items = new List<AlbumItem>();
        for (var i = 0; i < n; i++)
        {
            var rel = $"DCIM\\100APPLE\\IMG_{i:0000}.JPG";
            Directory.CreateDirectory(Path.GetDirectoryName(sb.DestFile(rel))!);
            File.WriteAllBytes(sb.DestFile(rel), jpeg);
            var date = new DateTime(2024, 5, 1, 12, 0, 0).AddMinutes(i * 90);
            items.Add(new AlbumItem(new LocalMedia(rel, jpeg.Length, date), date, null, null, null));
        }
        DuplicateService.Find(sb.Dest, items.Take(8).ToList()); // calentamiento (JIT, WIC)
        File.Delete(Path.Combine(ManifestStore.MetaFolder(sb.Dest), "dhash.json"));

        var clock = Stopwatch.StartNew();
        var groups = DuplicateService.Find(sb.Dest, items);
        var find = clock.Elapsed;

        clock.Restart();
        foreach (var it in items)
            using (var s = File.OpenRead(sb.DestFile(it.Media.RelativePath)))
                _ = BitmapDecoder.Create(s, BitmapCreateOptions.DelayCreation | BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.None).Frames[0].PixelWidth;
        var header = clock.Elapsed;

        _out.WriteLine($"N={n}: Find (con 4 hilos) {find.TotalMilliseconds:F0} ms = {find.TotalMilliseconds / n:F1} ms/foto; "
            + $"solo la apertura de cabecera, en serie: {header.TotalMilliseconds:F0} ms = {header.TotalMilliseconds / n:F1} ms/foto; grupos: {groups.Count}");
        Assert.True(find > TimeSpan.Zero);
    }
}
