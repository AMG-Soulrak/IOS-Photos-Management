using System.Windows.Media;
using System.Windows.Media.Imaging;
using IPhonePhotos.Core.Organize;
using Xunit;

namespace IPhonePhotos.Tests;

public class ReceiptTests
{
    private static void Paper(string path, int w, int h)
    {
        var px = new byte[w * h * 3];
        for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
            {
                var ink = y % 16 < 2 && x > w / 8 && x < w * 7 / 8;
                var i = (y * w + x) * 3;
                px[i] = px[i + 1] = px[i + 2] = ink ? (byte)20 : (byte)245;
            }
        var enc = new JpegBitmapEncoder { QualityLevel = 95 };
        enc.Frames.Add(BitmapFrame.Create(BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgr24, null, px, w * 3)));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var fs = File.Create(path);
        enc.Save(fs);
    }

    [Fact]
    public void A_tall_narrow_paper_is_a_receipt_and_a_normal_sheet_is_not()
    {
        using var sb = new Sandbox();
        Paper(Path.Combine(sb.Dest, "DCIM", "IMG_0001.JPG"), 100, 260); // ticket: largo y estrecho
        Paper(Path.Combine(sb.Dest, "DCIM", "IMG_0002.JPG"), 160, 160); // folio

        var found = DiscardService.Find(sb.Dest, Album.Load(sb.Dest).Items, null, default);

        Assert.True(found.Single(c => c.Item.Media.RelativePath.EndsWith("IMG_0001.JPG")).Receipt);
        Assert.False(found.Single(c => c.Item.Media.RelativePath.EndsWith("IMG_0002.JPG")).Receipt);
    }
}
