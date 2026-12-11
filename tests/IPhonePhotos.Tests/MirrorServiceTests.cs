using IPhonePhotos.Core.Transfer;
using Xunit;

namespace IPhonePhotos.Tests;

public class MirrorServiceTests
{
    [Fact]
    public async Task Copies_only_what_is_missing_never_deletes_and_refuses_nested_folders()
    {
        using var sb = new Sandbox();
        sb.AddPhoto(Path.Combine("2024", "01", "a.heic"), 3000, 1);
        sb.AddPhoto(Path.Combine("2024", "01", "b.heic"), 3100, 2);
        var mirror = Path.Combine(sb.Root, "espejo");
        var source = Path.Combine(sb.Root, "iphone");

        var first = await MirrorService.RunAsync(source, mirror, null, default);
        Assert.Equal(2, first.Copied);
        Assert.NotNull(MirrorService.LastMirror(mirror));

        File.WriteAllText(Path.Combine(mirror, "solo-en-espejo.txt"), "x"); // lo que ya está en el espejo no se toca
        sb.AddPhoto(Path.Combine("2024", "02", "c.heic"), 3200, 3);
        var second = await MirrorService.RunAsync(source, mirror, null, default);
        Assert.Equal((1, 2, 0), (second.Copied, second.Skipped, second.Failed));
        Assert.True(File.Exists(Path.Combine(mirror, "solo-en-espejo.txt")));

        await Assert.ThrowsAsync<ArgumentException>(() => MirrorService.RunAsync(source, Path.Combine(source, "dentro"), null, default));
    }
}
