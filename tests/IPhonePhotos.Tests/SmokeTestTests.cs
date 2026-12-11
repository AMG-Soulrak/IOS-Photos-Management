using IPhonePhotos.Core;
using IPhonePhotos.Core.Backends;
using IPhonePhotos.Core.Transfer;
using Xunit;

namespace IPhonePhotos.Tests;

public class SmokeTestTests
{
    [Fact]
    public async Task Copies_a_spread_sample_verifies_it_and_leaves_the_source_untouched()
    {
        using var sb = new Sandbox();
        for (var i = 0; i < 50; i++) sb.AddPhoto(Path.Combine("DCIM", "100APPLE", $"IMG_{i:0000}.MOV"), 3000 + i, seed: i + 1);
        var before = Directory.GetFiles(sb.Source, "*", SearchOption.AllDirectories).Length;
        var provider = new LocalFolderProvider(sb.Source);
        var log = new ActivityLog();

        var report = await SmokeTest.RunAsync(new BackendSelector(new[] { provider }, log), log, provider.Discover().Single(), null, null, default);

        try
        {
            Assert.True(report.Ok, report.Text);
            Assert.Contains("Copia: 20 archivos", report.Text);
            Assert.Equal(before, Directory.GetFiles(sb.Source, "*", SearchOption.AllDirectories).Length);
        }
        finally { if (Directory.Exists(report.Folder)) Directory.Delete(report.Folder, true); }
    }
}
