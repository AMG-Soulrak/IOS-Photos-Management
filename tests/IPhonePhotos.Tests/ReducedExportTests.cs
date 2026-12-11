using System.Windows.Media;
using System.Windows.Media.Imaging;
using IPhonePhotos.Core.Conversion;
using Xunit;

namespace IPhonePhotos.Tests;

public class ReducedExportTests
{
    [Fact]
    public void Exports_smaller_copies_and_leaves_the_originals_alone()
    {
        using var sb = new Sandbox();
        const int size = 400;
        var px = new byte[size * size * 3];
        new Random(1).NextBytes(px);
        var bmp = BitmapSource.Create(size, size, 96, 96, PixelFormats.Bgr24, null, px, size * 3);
        var enc = new JpegBitmapEncoder { QualityLevel = 90 };
        enc.Frames.Add(BitmapFrame.Create(bmp));
        var original = Path.Combine(sb.Dest, "a.jpg");
        using (var fs = File.Create(original)) enc.Save(fs);
        var before = new FileInfo(original).Length;
        var target = Path.Combine(sb.Root, "compartir");

        var result = ReducedExport.Run(sb.Dest, new[] { "a.jpg", "a.jpg", "no-existe.jpg" }, target, 100, 80, null, default);

        Assert.Equal(2, result.Converted); // el repetido recibe otro nombre, no pisa al primero
        Assert.Single(result.Failed);
        Assert.Equal(new[] { "a (2).jpg", "a.jpg" }, Directory.GetFiles(target).Select(Path.GetFileName).Order().ToArray());
        using var small = File.OpenRead(Path.Combine(target, "a.jpg"));
        Assert.Equal(100, BitmapDecoder.Create(small, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0].PixelWidth);
        Assert.Equal(before, new FileInfo(original).Length);
    }
}
