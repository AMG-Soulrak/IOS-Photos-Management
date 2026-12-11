using IPhonePhotos.Core;
using IPhonePhotos.Core.Backends;
using IPhonePhotos.Core.Transfer;
using Xunit;

namespace IPhonePhotos.Tests;

public class FreeUpReportTests
{
    [Fact]
    public async Task Lists_only_deep_verified_files_that_are_still_intact_on_the_pc()
    {
        using var sb = new Sandbox();
        for (var i = 0; i < 4; i++) sb.AddPhoto(Path.Combine("DCIM", "100APPLE", $"IMG_{i}.MOV"), 3000 + i, i + 1);
        var provider = new LocalFolderProvider(sb.Source);
        var log = new ActivityLog();
        var selector = new BackendSelector(new[] { provider }, log);
        var device = provider.Discover().Single();
        await new TransferSession(selector, log).RunAsync(device, new IPhonePhotos.Core.Models.TransferOptions { DestinationRoot = sb.Dest }, null, null, default);

        Assert.Equal(0, FreeUpReport.Build(sb.Dest).Files); // copiado pero sin verificación a fondo: no se ofrece nada

        var (backend, _) = await selector.OpenBestAsync(device, false, default);
        using (backend)
        using (var store = IPhonePhotos.Core.Manifest.ManifestStore.Open(sb.Dest))
            await new VerificationService(log).VerifyDeepAsync(backend, store, sb.Dest, null, default);
        var report = FreeUpReport.Build(sb.Dest);
        Assert.Equal(4, report.Files);

        File.Delete(Directory.GetFiles(sb.Dest, "IMG_0.MOV", SearchOption.AllDirectories).Single()); // si falta en el PC, ya no cuenta
        Assert.Equal(3, FreeUpReport.Build(sb.Dest).Files);
        Assert.Contains("NO los borra", report.ListText);
        Assert.Equal(4, Directory.GetFiles(sb.Source, "*", SearchOption.AllDirectories).Length); // el origen intacto
    }
}
