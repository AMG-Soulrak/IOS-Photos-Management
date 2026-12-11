using System.Diagnostics;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.UIA3;

namespace IPhonePhotos.UiTests;

/// <summary>
/// Lanza IPhonePhotos.exe desde una copia en una carpeta temporal (así iphotos.settings.json no toca el de la compilación)
/// con una biblioteca de fotos sintética. Sin iPhone. Hace falta un escritorio interactivo (en CI, windows-latest lo tiene).
/// </summary>
public class AppFixture : IDisposable
{
    public string Root { get; } = Path.Combine(Path.GetTempPath(), "iphotos-ui-" + Guid.NewGuid().ToString("N")[..8]);
    public string Photos => Path.Combine(Root, "fotos");
    public Application App { get; }
    public UIA3Automation Automation { get; } = new();
    public Window Main { get; }

    public AppFixture() : this("") { }

    protected AppFixture(string extraArgs)
    {
        var bin = Path.Combine(Root, "app");
        Directory.CreateDirectory(bin);
        CopyDir(FindAppOutput(), bin);
        Directory.CreateDirectory(Photos);
        for (var i = 1; i <= 6; i++) WriteJpeg(Path.Combine(Photos, $"IMG_{i:0000}.jpg"), (byte)(40 * i));
        // Solo en local: IPHOTOS_UI_VIDEOS=<vídeo1;vídeo2> copia esos vídeos a la biblioteca para ver la pestaña Vídeos.
        foreach (var v in (Environment.GetEnvironmentVariable("IPHOTOS_UI_VIDEOS") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries))
            File.Copy(v, Path.Combine(Photos, Path.GetFileName(v)), true);

        App = Application.Launch(new ProcessStartInfo(Path.Combine(bin, "IPhonePhotos.exe"), $"--dest \"{Photos}\" {extraArgs}") { UseShellExecute = false });
        Main = App.GetMainWindow(Automation, TimeSpan.FromSeconds(30)) ?? throw new InvalidOperationException("La ventana principal no abrió.");
    }

    /// <summary>La compilación de la app en la misma configuración (Debug/Release) que estas pruebas.</summary>
    private static string FindAppOutput()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory.TrimEnd('\\', '/')); // ...\tests\IPhonePhotos.UiTests\bin\<cfg>\<tfm>
        var tfm = dir.Name; var cfg = dir.Parent!.Name;
        var repo = dir.Parent.Parent!.Parent!.Parent!.Parent!.FullName;
        var path = Path.Combine(repo, "src", "IPhonePhotos.App", "bin", cfg, tfm);
        return File.Exists(Path.Combine(path, "IPhonePhotos.exe")) ? path : throw new FileNotFoundException("No está la app compilada", path);
    }

    private static void CopyDir(string from, string to)
    {
        foreach (var f in Directory.GetFiles(from, "*", SearchOption.AllDirectories))
        {
            var dest = Path.Combine(to, Path.GetRelativePath(from, f));
            Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
            File.Copy(f, dest, true);
        }
    }

    private static void WriteJpeg(string path, byte shade)
    {
        const int w = 320, h = 240;
        var px = new byte[w * h * 3];
        for (var i = 0; i < px.Length; i += 3) { px[i] = shade; px[i + 1] = (byte)(255 - shade); px[i + 2] = (byte)(i / 3 % 251); }
        var enc = new JpegBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(BitmapSource.Create(w, h, 96, 96, PixelFormats.Rgb24, null, px, w * 3)));
        using var s = File.Create(path);
        enc.Save(s);
    }

    public void Dispose()
    {
        try { App.Close(); } catch { /* ya cerrada */ }
        try { if (!App.HasExited) App.Kill(); } catch { }
        Automation.Dispose();
        try { Directory.Delete(Root, true); } catch { /* el antivirus puede retenerla un momento */ }
    }
}
